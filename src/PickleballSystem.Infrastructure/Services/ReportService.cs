using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Common;
using PickleballSystem.Application.Reports;
using PickleballSystem.Domain.Common;
using PickleballSystem.Domain.Entities;
using PickleballSystem.Domain.Enums;
using PickleballSystem.Infrastructure.Persistence;

namespace PickleballSystem.Infrastructure.Services;

/// <summary>
/// Read-only reports. Everything is calculated per branch in the branch's own local days and
/// then combined. The tenant query filter limits every query to the caller's organization.
/// Revenue is net: money received (by payment time) minus money refunded (by refund time).
/// </summary>
public class ReportService : IReportService {
    private const int SliceMinutes = RateSchedule.SliceMinutes;

    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public ReportService(AppDbContext dbContext, ITenantContext tenantContext) {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    private sealed record MoneyRow(DateTime AtUtc, decimal Amount, PaymentMethod Method);

    private sealed record BookingRow(Guid CourtId, Guid CustomerId, BookingStatus Status, DateTime StartUtc, DateTime EndUtc);

    private sealed class DayCounter {
        public int Total { get; set; }

        public int Cancelled { get; set; }

        public int NoShow { get; set; }

        public int BookedMinutes { get; set; }
    }

    // ------------------------------------------------------------------ sales

    public async Task<Result<SalesReportDto>> GetSalesReportAsync(SalesReportRequest request, CancellationToken cancellationToken) {
        if (_tenantContext.OrganizationId is null) {
            return Result<SalesReportDto>.Invalid(ReportSupport.NoOrganizationMessage);
        }

        var rangeError = ReportSupport.ValidateRange(request.From, request.To);
        if (rangeError is not null) {
            return Result<SalesReportDto>.Invalid(rangeError);
        }

        var from = request.From!.Value;
        var to = request.To!.Value;

        var branches = await LoadBranchesAsync(request.BranchId, cancellationToken);
        if (request.BranchId.HasValue && branches.Count == 0) {
            return Result<SalesReportDto>.NotFound("Branch not found.");
        }

        var filterError = await CheckCourtAndCustomerAsync(request.CourtId, request.CustomerId, cancellationToken);
        if (filterError is not null) {
            return Result<SalesReportDto>.NotFound(filterError);
        }

        var periods = new SortedDictionary<DateOnly, MoneyTotals>();
        foreach (var periodStart in PeriodStarts(from, to, request.GroupBy)) {
            periods[periodStart] = new MoneyTotals();
        }

        var byMethod = new Dictionary<PaymentMethod, MoneyTotals>();
        var totals = new MoneyTotals();

        foreach (var branch in branches) {
            var scope = BranchScope.Create(branch, from, to);

            var payments = await LoadPaymentsAsync(scope, request, cancellationToken);
            foreach (var payment in payments) {
                var key = PeriodStart(scope.LocalDate(payment.AtUtc), request.GroupBy);

                if (periods.TryGetValue(key, out var period)) {
                    period.Gross += payment.Amount;
                    period.PaymentCount++;
                }

                var methodTotals = ReportSupport.GetOrCreate(byMethod, payment.Method);
                methodTotals.Gross += payment.Amount;
                methodTotals.PaymentCount++;

                totals.Gross += payment.Amount;
                totals.PaymentCount++;
            }

            var refunds = await LoadRefundsAsync(scope, request, cancellationToken);
            foreach (var refund in refunds) {
                var key = PeriodStart(scope.LocalDate(refund.AtUtc), request.GroupBy);

                if (periods.TryGetValue(key, out var period)) {
                    period.Refunded += refund.Amount;
                    period.RefundCount++;
                }

                var methodTotals = ReportSupport.GetOrCreate(byMethod, refund.Method);
                methodTotals.Refunded += refund.Amount;
                methodTotals.RefundCount++;

                totals.Refunded += refund.Amount;
                totals.RefundCount++;
            }
        }

        var report = new SalesReportDto {
            From = from,
            To = to,
            GroupBy = request.GroupBy,
            CurrencyCode = await GetCurrencyCodeAsync(cancellationToken),
            Totals = ToSalesTotals(new SalesTotalsDto(), totals),
            Periods = periods
                .Select(item => ToSalesTotals(
                    new SalesPeriodDto {
                        PeriodStart = item.Key,
                        Label = PeriodLabel(item.Key, request.GroupBy)
                    },
                    item.Value))
                .ToList(),
            ByMethod = byMethod
                .OrderBy(item => item.Key)
                .Select(item => ToSalesTotals(new SalesMethodDto { Method = item.Key }, item.Value))
                .ToList()
        };

        return Result<SalesReportDto>.Ok(report);
    }

    private async Task<List<MoneyRow>> LoadPaymentsAsync(BranchScope scope, SalesReportRequest request, CancellationToken cancellationToken) {
        var branchId = scope.Branch.Id;
        var startUtc = scope.StartUtc;
        var endUtc = scope.EndUtc;

        var query = _dbContext.Payments
            .AsNoTracking()
            .Where(payment => payment.BranchId == branchId
                && payment.PaidAtUtc >= startUtc
                && payment.PaidAtUtc < endUtc
                && (payment.Status == PaymentStatus.Paid || payment.Status == PaymentStatus.Refunded));

        if (request.CustomerId.HasValue) {
            var customerId = request.CustomerId.Value;
            query = query.Where(payment => payment.CustomerId == customerId);
        }

        if (request.Method.HasValue) {
            var method = request.Method.Value;
            query = query.Where(payment => payment.Method == method);
        }

        if (request.CourtId.HasValue) {
            var courtId = request.CourtId.Value;
            query = query.Where(payment => payment.Booking.CourtId == courtId);
        }

        return await query
            .Select(payment => new MoneyRow(payment.PaidAtUtc!.Value, payment.Amount, payment.Method))
            .ToListAsync(cancellationToken);
    }

    private async Task<List<MoneyRow>> LoadRefundsAsync(BranchScope scope, SalesReportRequest request, CancellationToken cancellationToken) {
        var branchId = scope.Branch.Id;
        var startUtc = scope.StartUtc;
        var endUtc = scope.EndUtc;

        var query = _dbContext.PaymentRefunds
            .AsNoTracking()
            .Where(refund => refund.Payment.BranchId == branchId
                && refund.CreatedAtUtc >= startUtc
                && refund.CreatedAtUtc < endUtc);

        if (request.CustomerId.HasValue) {
            var customerId = request.CustomerId.Value;
            query = query.Where(refund => refund.Payment.CustomerId == customerId);
        }

        if (request.Method.HasValue) {
            var method = request.Method.Value;
            query = query.Where(refund => refund.Method == method);
        }

        if (request.CourtId.HasValue) {
            var courtId = request.CourtId.Value;
            query = query.Where(refund => refund.Payment.Booking.CourtId == courtId);
        }

        return await query
            .Select(refund => new MoneyRow(refund.CreatedAtUtc, refund.Amount, refund.Method))
            .ToListAsync(cancellationToken);
    }

    private static T ToSalesTotals<T>(T target, MoneyTotals source)
        where T : SalesTotalsDto {
        target.GrossReceived = source.Gross;
        target.Refunded = source.Refunded;
        target.NetRevenue = source.Net;
        target.PaymentCount = source.PaymentCount;
        target.RefundCount = source.RefundCount;
        return target;
    }

    private static DateOnly PeriodStart(DateOnly date, ReportGrouping grouping) {
        switch (grouping) {
            case ReportGrouping.Week:
                // Weeks start on Monday.
                return date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

            case ReportGrouping.Month:
                return new DateOnly(date.Year, date.Month, 1);

            case ReportGrouping.Year:
                return new DateOnly(date.Year, 1, 1);

            default:
                return date;
        }
    }

    private static IEnumerable<DateOnly> PeriodStarts(DateOnly from, DateOnly to, ReportGrouping grouping) {
        var current = PeriodStart(from, grouping);

        while (current <= to) {
            yield return current;

            switch (grouping) {
                case ReportGrouping.Week:
                    current = current.AddDays(7);
                    break;

                case ReportGrouping.Month:
                    current = current.AddMonths(1);
                    break;

                case ReportGrouping.Year:
                    current = current.AddYears(1);
                    break;

                default:
                    current = current.AddDays(1);
                    break;
            }
        }
    }

    private static string PeriodLabel(DateOnly periodStart, ReportGrouping grouping) {
        var format = grouping switch {
            ReportGrouping.Month => "yyyy-MM",
            ReportGrouping.Year => "yyyy",
            _ => "yyyy-MM-dd"
        };

        return periodStart.ToString(format, CultureInfo.InvariantCulture);
    }

    // ------------------------------------------------------------------ bookings

    public async Task<Result<BookingReportDto>> GetBookingReportAsync(BookingReportRequest request, CancellationToken cancellationToken) {
        if (_tenantContext.OrganizationId is null) {
            return Result<BookingReportDto>.Invalid(ReportSupport.NoOrganizationMessage);
        }

        var rangeError = ReportSupport.ValidateRange(request.From, request.To);
        if (rangeError is not null) {
            return Result<BookingReportDto>.Invalid(rangeError);
        }

        var from = request.From!.Value;
        var to = request.To!.Value;

        var branches = await LoadBranchesAsync(request.BranchId, cancellationToken);
        if (request.BranchId.HasValue && branches.Count == 0) {
            return Result<BookingReportDto>.NotFound("Branch not found.");
        }

        var filterError = await CheckCourtAndCustomerAsync(request.CourtId, request.CustomerId, cancellationToken);
        if (filterError is not null) {
            return Result<BookingReportDto>.NotFound(filterError);
        }

        var statusCounts = new Dictionary<BookingStatus, int>();
        var days = new SortedDictionary<DateOnly, DayCounter>();
        for (var date = from; date <= to; date = date.AddDays(1)) {
            days[date] = new DayCounter();
        }

        var hourMinutes = new int[24];
        var hourStarts = new int[24];
        var courtRows = new List<CourtUtilizationDto>();
        var totalBookings = 0;
        var totalBookedMinutes = 0;

        foreach (var branch in branches) {
            var scope = BranchScope.Create(branch, from, to);

            var bookings = await LoadBookingsAsync(scope, request.CourtId, request.CustomerId, cancellationToken);

            var hoursRows = await _dbContext.OperatingHours
                .AsNoTracking()
                .Where(item => item.BranchId == branch.Id)
                .ToListAsync(cancellationToken);

            var availableMinutes = ReportSupport.AvailableMinutes(ReportSupport.OpenMinutesByDay(hoursRows), from, to);

            foreach (var booking in bookings) {
                totalBookings++;
                statusCounts[booking.Status] = statusCounts.GetValueOrDefault(booking.Status) + 1;

                var day = days[scope.LocalDate(booking.StartUtc)];
                day.Total++;

                if (booking.Status == BookingStatus.Cancelled) {
                    day.Cancelled++;
                }
                else if (booking.Status == BookingStatus.NoShow) {
                    day.NoShow++;
                }

                if (!ReportSupport.HoldsCourt(booking.Status)) {
                    continue;
                }

                var minutes = (int)(booking.EndUtc - booking.StartUtc).TotalMinutes;
                day.BookedMinutes += minutes;
                totalBookedMinutes += minutes;

                hourStarts[BranchTime.ToLocal(booking.StartUtc, scope.TimeZone).Hour]++;

                for (var slot = booking.StartUtc; slot < booking.EndUtc; slot = slot.AddMinutes(SliceMinutes)) {
                    hourMinutes[BranchTime.ToLocal(slot, scope.TimeZone).Hour] += SliceMinutes;
                }
            }

            var courtQuery = _dbContext.Courts.AsNoTracking().Where(court => court.BranchId == branch.Id);

            if (request.CourtId.HasValue) {
                var courtId = request.CourtId.Value;
                courtQuery = courtQuery.Where(court => court.Id == courtId);
            }

            var courts = await courtQuery.OrderBy(court => court.Name).ToListAsync(cancellationToken);

            foreach (var court in courts) {
                var courtBookings = bookings.Where(booking => booking.CourtId == court.Id && ReportSupport.HoldsCourt(booking.Status)).ToList();

                var bookedMinutes = courtBookings.Sum(booking => (int)(booking.EndUtc - booking.StartUtc).TotalMinutes);

                courtRows.Add(new CourtUtilizationDto {
                    CourtId = court.Id,
                    CourtName = court.Name,
                    BranchName = branch.Name,
                    BookingCount = courtBookings.Count,
                    BookedHours = ReportSupport.ToHours(bookedMinutes),
                    AvailableHours = ReportSupport.ToHours(availableMinutes),
                    UtilizationPercent = ReportSupport.Percent(bookedMinutes, availableMinutes)
                });
            }
        }

        var cancelled = statusCounts.GetValueOrDefault(BookingStatus.Cancelled);
        var noShow = statusCounts.GetValueOrDefault(BookingStatus.NoShow);

        var report = new BookingReportDto {
            From = from,
            To = to,
            TotalBookings = totalBookings,
            TotalBookedHours = ReportSupport.ToHours(totalBookedMinutes),
            CancellationRatePercent = ReportSupport.Percent(cancelled, totalBookings),
            NoShowRatePercent = ReportSupport.Percent(noShow, totalBookings),
            ByStatus = Enum.GetValues<BookingStatus>()
                .Select(status => new BookingStatusCountDto {
                    Status = status,
                    Count = statusCounts.GetValueOrDefault(status)
                })
                .ToList(),
            ByDay = days
                .Select(item => new BookingDayDto {
                    Date = item.Key,
                    Total = item.Value.Total,
                    Cancelled = item.Value.Cancelled,
                    NoShow = item.Value.NoShow,
                    BookedHours = ReportSupport.ToHours(item.Value.BookedMinutes)
                })
                .ToList(),
            PeakHours = Enumerable.Range(0, 24)
                .Select(hour => new PeakHourDto {
                    Hour = hour,
                    BookedHours = ReportSupport.ToHours(hourMinutes[hour]),
                    BookingsStarting = hourStarts[hour]
                })
                .ToList(),
            CourtUtilization = courtRows
        };

        return Result<BookingReportDto>.Ok(report);
    }

    private async Task<List<BookingRow>> LoadBookingsAsync(BranchScope scope, Guid? courtId, Guid? customerId, CancellationToken cancellationToken) {
        var branchId = scope.Branch.Id;
        var startUtc = scope.StartUtc;
        var endUtc = scope.EndUtc;

        var query = _dbContext.Bookings
            .AsNoTracking()
            .Where(booking => booking.BranchId == branchId
                && booking.StartTimeUtc >= startUtc
                && booking.StartTimeUtc < endUtc);

        if (courtId.HasValue) {
            var court = courtId.Value;
            query = query.Where(booking => booking.CourtId == court);
        }

        if (customerId.HasValue) {
            var customer = customerId.Value;
            query = query.Where(booking => booking.CustomerId == customer);
        }

        return await query
            .Select(booking => new BookingRow(
                booking.CourtId,
                booking.CustomerId,
                booking.Status,
                booking.StartTimeUtc,
                booking.EndTimeUtc))
            .ToListAsync(cancellationToken);
    }

    // ------------------------------------------------------------------ top customers

    public async Task<Result<TopCustomersReportDto>> GetTopCustomersAsync(TopCustomersRequest request, CancellationToken cancellationToken) {
        if (_tenantContext.OrganizationId is null) {
            return Result<TopCustomersReportDto>.Invalid(ReportSupport.NoOrganizationMessage);
        }

        var rangeError = ReportSupport.ValidateRange(request.From, request.To);
        if (rangeError is not null) {
            return Result<TopCustomersReportDto>.Invalid(rangeError);
        }

        var from = request.From!.Value;
        var to = request.To!.Value;

        var branches = await LoadBranchesAsync(request.BranchId, cancellationToken);
        if (request.BranchId.HasValue && branches.Count == 0) {
            return Result<TopCustomersReportDto>.NotFound("Branch not found.");
        }

        var received = new Dictionary<Guid, decimal>();
        var refunded = new Dictionary<Guid, decimal>();
        var bookingCounts = new Dictionary<Guid, int>();

        foreach (var branch in branches) {
            var scope = BranchScope.Create(branch, from, to);
            var branchId = branch.Id;
            var startUtc = scope.StartUtc;
            var endUtc = scope.EndUtc;

            var paid = await _dbContext.Payments
                .AsNoTracking()
                .Where(payment => payment.BranchId == branchId
                    && payment.PaidAtUtc >= startUtc
                    && payment.PaidAtUtc < endUtc
                    && (payment.Status == PaymentStatus.Paid || payment.Status == PaymentStatus.Refunded))
                .GroupBy(payment => payment.CustomerId)
                .Select(group => new { CustomerId = group.Key, Total = group.Sum(payment => payment.Amount) })
                .ToListAsync(cancellationToken);

            foreach (var item in paid) {
                received[item.CustomerId] = received.GetValueOrDefault(item.CustomerId) + item.Total;
            }

            var returned = await _dbContext.PaymentRefunds
                .AsNoTracking()
                .Where(refund => refund.Payment.BranchId == branchId
                    && refund.CreatedAtUtc >= startUtc
                    && refund.CreatedAtUtc < endUtc)
                .GroupBy(refund => refund.Payment.CustomerId)
                .Select(group => new { CustomerId = group.Key, Total = group.Sum(refund => refund.Amount) })
                .ToListAsync(cancellationToken);

            foreach (var item in returned) {
                refunded[item.CustomerId] = refunded.GetValueOrDefault(item.CustomerId) + item.Total;
            }

            var bookings = await _dbContext.Bookings
                .AsNoTracking()
                .Where(booking => booking.BranchId == branchId
                    && booking.StartTimeUtc >= startUtc
                    && booking.StartTimeUtc < endUtc
                    && booking.Status != BookingStatus.Cancelled
                    && booking.Status != BookingStatus.NoShow)
                .GroupBy(booking => booking.CustomerId)
                .Select(group => new { CustomerId = group.Key, Count = group.Count() })
                .ToListAsync(cancellationToken);

            foreach (var item in bookings) {
                bookingCounts[item.CustomerId] = bookingCounts.GetValueOrDefault(item.CustomerId) + item.Count;
            }
        }

        var customerIds = received.Keys
            .Union(refunded.Keys)
            .Union(bookingCounts.Keys)
            .ToList();

        var ranked = customerIds
            .Select(id => new {
                CustomerId = id,
                NetSpending = received.GetValueOrDefault(id) - refunded.GetValueOrDefault(id),
                BookingCount = bookingCounts.GetValueOrDefault(id)
            })
            .OrderByDescending(item => item.NetSpending)
            .ThenByDescending(item => item.BookingCount)
            .Take(request.Top)
            .ToList();

        var topIds = ranked.Select(item => item.CustomerId).ToList();

        var customers = await _dbContext.Customers
            .AsNoTracking()
            .Where(customer => topIds.Contains(customer.Id))
            .ToListAsync(cancellationToken);

        var report = new TopCustomersReportDto {
            From = from,
            To = to,
            CurrencyCode = await GetCurrencyCodeAsync(cancellationToken),
            Customers = ranked
                .Select(item => {
                    var customer = customers.FirstOrDefault(candidate => candidate.Id == item.CustomerId);

                    return new TopCustomerDto {
                        CustomerId = item.CustomerId,
                        CustomerCode = customer?.CustomerCode ?? string.Empty,
                        CustomerName = customer is null ? string.Empty : $"{customer.FirstName} {customer.LastName}",
                        BookingCount = item.BookingCount,
                        NetSpending = item.NetSpending
                    };
                })
                .ToList()
        };

        return Result<TopCustomersReportDto>.Ok(report);
    }

    // ------------------------------------------------------------------ helpers

    private async Task<List<Branch>> LoadBranchesAsync(Guid? branchId, CancellationToken cancellationToken) {
        IQueryable<Branch> query = _dbContext.Branches.AsNoTracking();

        if (branchId.HasValue) {
            var id = branchId.Value;
            query = query.Where(branch => branch.Id == id);
        }

        return await query.OrderBy(branch => branch.Name).ToListAsync(cancellationToken);
    }

    private async Task<string?> CheckCourtAndCustomerAsync(Guid? courtId, Guid? customerId, CancellationToken cancellationToken) {
        if (courtId.HasValue && !await _dbContext.Courts.AnyAsync(court => court.Id == courtId.Value, cancellationToken)) {
            return "Court not found.";
        }

        if (customerId.HasValue && !await _dbContext.Customers.AnyAsync(customer => customer.Id == customerId.Value, cancellationToken)) {
            return "Customer not found.";
        }

        return null;
    }

    private async Task<string> GetCurrencyCodeAsync(CancellationToken cancellationToken) {
        var currencyCode = await _dbContext.Organizations
            .AsNoTracking()
            .Select(organization => organization.CurrencyCode)
            .FirstOrDefaultAsync(cancellationToken);

        return currencyCode ?? "PHP";
    }
}
