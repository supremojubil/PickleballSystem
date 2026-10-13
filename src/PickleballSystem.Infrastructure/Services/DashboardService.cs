using Microsoft.EntityFrameworkCore;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Common;
using PickleballSystem.Application.Dashboard;
using PickleballSystem.Application.Payments;
using PickleballSystem.Domain.Common;
using PickleballSystem.Domain.Entities;
using PickleballSystem.Domain.Enums;
using PickleballSystem.Infrastructure.Persistence;

namespace PickleballSystem.Infrastructure.Services;

/// <summary>
/// The numbers for the front page. "Today" and "this month" are calculated per branch in the
/// branch's own local time, then added together. Nothing is cached or stored: every figure is
/// read from the live data, so it is always current.
/// </summary>
public class DashboardService : IDashboardService {
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly TimeProvider _timeProvider;

    public DashboardService(AppDbContext dbContext, ITenantContext tenantContext, TimeProvider timeProvider) {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _timeProvider = timeProvider;
    }

    public async Task<Result<DashboardDto>> GetDashboardAsync(DashboardRequest request, CancellationToken cancellationToken) {
        var organizationId = _tenantContext.OrganizationId;
        if (organizationId is null) {
            return Result<DashboardDto>.Invalid(ReportSupport.NoOrganizationMessage);
        }

        IQueryable<Branch> branchQuery = _dbContext.Branches.AsNoTracking().Where(branch => branch.IsActive);

        if (request.BranchId.HasValue) {
            var requestedBranchId = request.BranchId.Value;
            branchQuery = branchQuery.Where(branch => branch.Id == requestedBranchId);
        }

        var branches = await branchQuery.OrderBy(branch => branch.Name).ToListAsync(cancellationToken);

        if (request.BranchId.HasValue && branches.Count == 0) {
            return Result<DashboardDto>.NotFound("Branch not found or inactive.");
        }

        var organization = await _dbContext.Organizations
            .AsNoTracking()
            .FirstAsync(item => item.Id == organizationId.Value, cancellationToken);

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var todayByMethod = new Dictionary<PaymentMethod, MoneyTotals>();
        var monthTotals = new MoneyTotals();
        var statusCounts = new Dictionary<BookingStatus, int>();
        var courts = new DashboardCourtsDto();
        var bookedMinutesToday = 0;
        var availableMinutesToday = 0;

        foreach (var branch in branches) {
            var timeZone = BranchTime.FindTimeZone(branch.TimeZoneId) ?? TimeZoneInfo.Utc;
            var localNow = BranchTime.ToLocal(nowUtc, timeZone);
            var today = DateOnly.FromDateTime(localNow);

            var todayScope = BranchScope.Create(branch, today, today);
            var monthScope = BranchScope.Create(branch, new DateOnly(today.Year, today.Month, 1), today);

            // Revenue today and month to date.
            await ReportSupport.AddRevenueAsync(_dbContext, branch.Id, todayScope.StartUtc, todayScope.EndUtc, todayByMethod, cancellationToken);

            var monthByMethod = new Dictionary<PaymentMethod, MoneyTotals>();
            await ReportSupport.AddRevenueAsync(_dbContext, branch.Id, monthScope.StartUtc, monthScope.EndUtc, monthByMethod, cancellationToken);

            foreach (var item in monthByMethod.Values) {
                monthTotals.Add(item);
            }

            // Bookings that start today.
            var branchId = branch.Id;
            var startUtc = todayScope.StartUtc;
            var endUtc = todayScope.EndUtc;

            var todaysBookings = await _dbContext.Bookings
                .AsNoTracking()
                .Where(booking => booking.BranchId == branchId
                    && booking.StartTimeUtc >= startUtc
                    && booking.StartTimeUtc < endUtc)
                .Select(booking => new { 
                    booking.Status,
                    booking.StartTimeUtc,
                    booking.EndTimeUtc
                })
                .ToListAsync(cancellationToken);

            foreach (var booking in todaysBookings) {
                statusCounts[booking.Status] = statusCounts.GetValueOrDefault(booking.Status) + 1;

                if (ReportSupport.HoldsCourt(booking.Status)) {
                    bookedMinutesToday += (int)(booking.EndTimeUtc - booking.StartTimeUtc).TotalMinutes;
                }
            }

            // Courts right now, and today's capacity.
            var branchCourts = await _dbContext.Courts
                .AsNoTracking()
                .Where(court => court.BranchId == branchId)
                .Select(court => new { court.Id, court.Status })
                .ToListAsync(cancellationToken);

            var hoursRows = await _dbContext.OperatingHours
                .AsNoTracking()
                .Where(item => item.BranchId == branchId)
                .ToListAsync(cancellationToken);

            var todayHours = hoursRows.FirstOrDefault(item => item.DayOfWeek == localNow.DayOfWeek);
            var minuteOfDay = localNow.Hour * 60 + localNow.Minute;

            var isOpenNow = todayHours is not null
                && !todayHours.IsClosed
                && todayHours.OpenTime.HasValue
                && todayHours.CloseTime.HasValue
                && minuteOfDay >= RateSchedule.StartMinutes(todayHours.OpenTime.Value)
                && minuteOfDay < BranchTime.ClosingMinutes(todayHours.CloseTime.Value);

            var courtIds = branchCourts.Select(court => court.Id).ToList();
            var currentSlotWindowStart = nowUtc.AddMinutes(-RateSchedule.SliceMinutes);

            // The slot that contains "now" starts within the last 30 minutes.
            var occupiedCourtIds = (await _dbContext.BookingSlots
                .AsNoTracking()
                .Where(slot => courtIds.Contains(slot.CourtId)
                    && slot.SlotStartUtc > currentSlotWindowStart
                    && slot.SlotStartUtc <= nowUtc)
                .Select(slot => slot.CourtId)
                .Distinct()
                .ToListAsync(cancellationToken))
                .ToHashSet();

            foreach (var court in branchCourts) {
                courts.Total++;

                if (court.Status == CourtStatus.Maintenance) {
                    courts.Maintenance++;
                }
                else if (court.Status == CourtStatus.Closed) {
                    courts.Closed++;
                }
                else if (!isOpenNow) {
                    courts.OutsideOperatingHours++;
                }
                else if (occupiedCourtIds.Contains(court.Id)) {
                    courts.Occupied++;
                }
                else {
                    courts.Available++;
                }
            }

            var openMinutesToday = ReportSupport.OpenMinutesByDay(hoursRows).GetValueOrDefault(localNow.DayOfWeek);
            var playableCourts = branchCourts.Count(court => court.Status == CourtStatus.Available);
            availableMinutesToday += openMinutesToday * playableCourts;
        }

        var todayTotals = new MoneyTotals();
        foreach (var item in todayByMethod.Values) {
            todayTotals.Add(item);
        }

        var branchIds = branches.Select(branch => branch.Id).ToList();

        var dashboard = new DashboardDto {
            GeneratedAtUtc = nowUtc,
            CurrencyCode = organization.CurrencyCode,
            BranchId = request.BranchId,
            RevenueToday = ToRevenue(todayTotals),
            RevenueTodayByMethod = todayByMethod
                .OrderBy(item => item.Key)
                .Select(item => new DashboardMethodRevenueDto {
                    Method = item.Key,
                    NetRevenue = item.Value.Net,
                    PaymentCount = item.Value.PaymentCount
                })
                .ToList(),
            RevenueMonthToDate = ToRevenue(monthTotals),
            BookingsToday = new DashboardBookingsDto {
                Total = statusCounts.Values.Sum(),
                Pending = statusCounts.GetValueOrDefault(BookingStatus.Pending),
                Confirmed = statusCounts.GetValueOrDefault(BookingStatus.Confirmed),
                CheckedIn = statusCounts.GetValueOrDefault(BookingStatus.CheckedIn),
                Completed = statusCounts.GetValueOrDefault(BookingStatus.Completed),
                Cancelled = statusCounts.GetValueOrDefault(BookingStatus.Cancelled),
                NoShow = statusCounts.GetValueOrDefault(BookingStatus.NoShow)
            },
            Courts = courts,
            UtilizationToday = new DashboardUtilizationDto {
                BookedHours = ReportSupport.ToHours(bookedMinutesToday),
                AvailableHours = ReportSupport.ToHours(availableMinutesToday),
                UtilizationPercent = ReportSupport.Percent(bookedMinutesToday, availableMinutesToday)
            },
            Customers = await LoadCustomersAsync(organization, nowUtc, cancellationToken),
            UpcomingBookings = await LoadUpcomingAsync(branchIds, nowUtc, request.UpcomingCount, cancellationToken),
            RecentTransactions = await LoadRecentTransactionsAsync(branchIds, request.RecentTransactionCount, cancellationToken)
        };

        return Result<DashboardDto>.Ok(dashboard);
    }

    private static DashboardRevenueDto ToRevenue(MoneyTotals totals) {
        return new DashboardRevenueDto {
            GrossReceived = totals.Gross,
            Refunded = totals.Refunded,
            NetRevenue = totals.Net,
            PaymentCount = totals.PaymentCount
        };
    }

    private async Task<DashboardCustomersDto> LoadCustomersAsync(Organization organization, DateTime nowUtc, CancellationToken cancellationToken) {
        var timeZone = BranchTime.FindTimeZone(organization.TimeZoneId) ?? TimeZoneInfo.Utc;
        var localNow = BranchTime.ToLocal(nowUtc, timeZone);
        var monthStartUtc = BranchTime.ToUtc(new DateTime(localNow.Year, localNow.Month, 1), timeZone);

        return new DashboardCustomersDto {
            Total = await _dbContext.Customers.CountAsync(cancellationToken),
            Active = await _dbContext.Customers.CountAsync(customer => customer.Status == CustomerStatus.Active, cancellationToken),
            NewThisMonth = await _dbContext.Customers.CountAsync(customer => customer.CreatedAtUtc >= monthStartUtc, cancellationToken)
        };
    }

    private async Task<List<DashboardUpcomingBookingDto>> LoadUpcomingAsync(List<Guid> branchIds, DateTime nowUtc, int count, CancellationToken cancellationToken) {
        // Still to be played: not finished yet, and holding a court that has not been used up.
        var bookings = await _dbContext.Bookings
            .AsNoTracking()
            .Include(booking => booking.Branch)
            .Include(booking => booking.Court)
            .Include(booking => booking.Customer)
            .Where(booking => branchIds.Contains(booking.BranchId)
                && booking.EndTimeUtc > nowUtc
                && (booking.Status == BookingStatus.Pending
                    || booking.Status == BookingStatus.Confirmed
                    || booking.Status == BookingStatus.CheckedIn))
            .OrderBy(booking => booking.StartTimeUtc)
            .Take(count)
            .ToListAsync(cancellationToken);

        var totals = await PaymentTotals.LoadAsync(
            _dbContext,
            bookings.Select(booking => booking.Id).ToList(),
            cancellationToken);

        return bookings
            .Select(booking => {
                var timeZone = BranchTime.FindTimeZone(booking.TimeZoneId) ?? TimeZoneInfo.Utc;
                totals.TryGetValue(booking.Id, out var amounts);

                var payment = BookingPaymentCalculator.Calculate(
                    booking.Status,
                    booking.TotalAmount,
                    amounts.GrossPaid,
                    amounts.Refunded);

                return new DashboardUpcomingBookingDto {
                    BookingId = booking.Id,
                    BookingCode = booking.BookingCode,
                    BranchName = booking.Branch.Name,
                    CourtName = booking.Court.Name,
                    CustomerName = $"{booking.Customer.FirstName} {booking.Customer.LastName}",
                    StartTime = BranchTime.ToLocal(booking.StartTimeUtc, timeZone),
                    EndTime = BranchTime.ToLocal(booking.EndTimeUtc, timeZone),
                    Status = booking.Status,
                    TotalAmount = booking.TotalAmount,
                    BalanceDue = payment.BalanceDue,
                    PaymentStatus = payment.PaymentStatus
                };
            })
            .ToList();
    }

    private async Task<List<DashboardTransactionDto>> LoadRecentTransactionsAsync(List<Guid> branchIds, int count, CancellationToken cancellationToken) {
        var payments = await _dbContext.Payments
            .AsNoTracking()
            .Where(payment => branchIds.Contains(payment.BranchId) && (payment.Status == PaymentStatus.Paid || payment.Status == PaymentStatus.Refunded))
            .OrderByDescending(payment => payment.PaidAtUtc)
            .Take(count)
            .Select(payment => new {
                payment.PaymentCode,
                BookingCode = payment.Booking.BookingCode,
                CustomerName = payment.Customer.FirstName + " " + payment.Customer.LastName,
                payment.Amount,
                payment.Method,
                At = payment.PaidAtUtc
            })
            .ToListAsync(cancellationToken);

        var refunds = await _dbContext.PaymentRefunds
            .AsNoTracking()
            .Where(refund => branchIds.Contains(refund.Payment.BranchId))
            .OrderByDescending(refund => refund.CreatedAtUtc)
            .Take(count)
            .Select(refund => new {
                PaymentCode = refund.Payment.PaymentCode,
                BookingCode = refund.Payment.Booking.BookingCode,
                CustomerName = refund.Payment.Customer.FirstName + " " + refund.Payment.Customer.LastName,
                refund.Amount,
                refund.Method,
                At = refund.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        var transactions = new List<DashboardTransactionDto>();

        transactions.AddRange(payments.Select(item => new DashboardTransactionDto {
            Type = "Payment",
            Code = item.PaymentCode,
            BookingCode = item.BookingCode,
            CustomerName = item.CustomerName,
            Amount = item.Amount,
            Method = item.Method,
            OccurredAtUtc = item.At.GetValueOrDefault()
        }));

        transactions.AddRange(refunds.Select(item => new DashboardTransactionDto {
            Type = "Refund",
            Code = item.PaymentCode,
            BookingCode = item.BookingCode,
            CustomerName = item.CustomerName,
            Amount = -item.Amount,
            Method = item.Method,
            OccurredAtUtc = item.At
        }));

        return transactions
            .OrderByDescending(item => item.OccurredAtUtc)
            .Take(count)
            .ToList();
    }
}
