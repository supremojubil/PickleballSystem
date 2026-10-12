using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Bookings;
using PickleballSystem.Application.Common;
using PickleballSystem.Application.Payments;
using PickleballSystem.Application.Pricing;
using PickleballSystem.Domain.Common;
using PickleballSystem.Domain.Entities;
using PickleballSystem.Domain.Enums;
using PickleballSystem.Infrastructure.Persistence;

namespace PickleballSystem.Infrastructure.Services;

public class BookingService : IBookingService {
    private const int MaxBookingHours = 8;
    private const int CheckInEarlyMinutes = 60;
    private const int MaxSaveAttempts = 5;
    private const string CourtTakenMessage = "The court is already booked for part of that time.";

    private readonly AppDbContext _dbContext;
    private readonly IPricingService _pricingService;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<BookingService> _logger;

    public BookingService(AppDbContext dbContext, IPricingService pricingService, ICurrentUser currentUser, TimeProvider timeProvider, ILogger<BookingService> logger) {
        _dbContext = dbContext;
        _pricingService = pricingService;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    // ------------------------------------------------------------------ queries

    public async Task<Result<PagedResult<BookingSummaryDto>>> SearchAsync(BookingSearchRequest request, CancellationToken cancellationToken) {
        IQueryable<Booking> query = _dbContext.Bookings.AsNoTracking()
            .Include(booking => booking.Branch)
            .Include(booking => booking.Court)
            .Include(booking => booking.Customer);

        if (request.BranchId.HasValue) {
            var branchId = request.BranchId.Value;
            query = query.Where(booking => booking.BranchId == branchId);
        }

        if (request.CourtId.HasValue) {
            var courtId = request.CourtId.Value;
            query = query.Where(booking => booking.CourtId == courtId);
        }

        if (request.CustomerId.HasValue) {
            var customerId = request.CustomerId.Value;
            query = query.Where(booking => booking.CustomerId == customerId);
        }

        if (request.Status.HasValue) {
            var status = request.Status.Value;
            query = query.Where(booking => booking.Status == status);
        }

        var filteredByDate = false;

        if (request.Date.HasValue) {
            if (!request.BranchId.HasValue) {
                return Result<PagedResult<BookingSummaryDto>>.Invalid("Date can only be used together with BranchId.");
            }
            var branch = await _dbContext.Branches.AsNoTracking().FirstOrDefaultAsync(item => item.Id == request.BranchId.Value, cancellationToken);
            if (branch is null) {
                return Result<PagedResult<BookingSummaryDto>>.NotFound("Branch not found.");
            }
            var timeZone = BranchTime.FindTimeZone(branch.TimeZoneId);
            if (timeZone is null) {
                return Result<PagedResult<BookingSummaryDto>>.Invalid($"The branch time zone '{branch.TimeZoneId}' is not recognized.");
            }
            var dayStartLocal = request.Date.Value.ToDateTime(TimeOnly.MinValue);
            var fromUtc = BranchTime.ToUtc(dayStartLocal, timeZone);
            var toUtc = BranchTime.ToUtc(dayStartLocal.AddDays(1), timeZone);
            query = query.Where(booking => booking.StartTimeUtc >= fromUtc && booking.StartTimeUtc < toUtc);
            filteredByDate = true;
        }

        var totalCount = await query.CountAsync(cancellationToken);

        // A single day reads best oldest-first; otherwise show the newest bookings first.
        var ordered = filteredByDate ? query.OrderBy(booking => booking.StartTimeUtc) : query.OrderByDescending(booking => booking.StartTimeUtc);

        var bookings = await ordered
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var page = new PagedResult<BookingSummaryDto> {
            Items = bookings.Select(booking => MapSummary(booking, new BookingSummaryDto())).ToList(),
            Page = request.Page,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };

        await ApplyPaymentSummariesAsync(page.Items, cancellationToken);

        return Result<PagedResult<BookingSummaryDto>>.Ok(page);
    }

    public async Task<Result<BookingDto>> GetBookingAsync(Guid bookingId, CancellationToken cancellationToken) {
        var booking = await _dbContext.Bookings
            .AsNoTracking()
            .Include(item => item.Branch)
            .Include(item => item.Court)
            .Include(item => item.Customer)
            .Include(item => item.PriceLines)
            .FirstOrDefaultAsync(item => item.Id == bookingId, cancellationToken);

        if (booking is null) {
            return Result<BookingDto>.NotFound("Booking not found.");
        }

        var detail = MapDetail(booking);
        await ApplyPaymentSummariesAsync(new[] { detail }, cancellationToken);

        return Result<BookingDto>.Ok(detail);
    }

    // ------------------------------------------------------------------ create

    public async Task<Result<BookingDto>> CreateBookingAsync(CreateBookingRequest request, CancellationToken cancellationToken) {
        if (request.StartTime is null || request.EndTime is null) {
            return Result<BookingDto>.Invalid("StartTime and EndTime are required.");
        }
        if (request.Source == BookingSource.Online) {
            return Result<BookingDto>.Invalid(
                "Online bookings are created through the customer portal, not by staff.");
        }
        var court = await _dbContext.Courts.AsNoTracking()
            .Include(item => item.Branch)
            .FirstOrDefaultAsync(item => item.Id == request.CourtId, cancellationToken);
        if (court is null) {
            return Result<BookingDto>.NotFound("Court not found.");
        }

        var customer = await _dbContext.Customers.AsNoTracking().FirstOrDefaultAsync(item => item.Id == request.CustomerId, cancellationToken);
        if (customer is null) {
            return Result<BookingDto>.NotFound("Customer not found.");
        }
        if (customer.Status != CustomerStatus.Active) {
            return Result<BookingDto>.Invalid("The customer is inactive and cannot make bookings.");
        }
        var courtError = CheckCourtIsBookable(court);
        if (courtError is not null) {
            return Result<BookingDto>.Invalid(courtError);
        }
        var startLocal = DateTime.SpecifyKind(request.StartTime.Value, DateTimeKind.Unspecified);
        var endLocal = DateTime.SpecifyKind(request.EndTime.Value, DateTimeKind.Unspecified);

        var (period, errors) = await ValidatePeriodAsync(court.Branch, startLocal, endLocal, cancellationToken);
        if (period is null) {
            return Result<BookingDto>.Invalid(errors.ToArray());
        }

        if (await IsCourtOccupiedAsync(court.Id, period.StartUtc, period.EndUtc, null, cancellationToken)) {
            return Result<BookingDto>.Conflict(CourtTakenMessage);
        }

        var quoteResult = await _pricingService.GetQuoteAsync(
            new PriceQuoteRequest {
                CourtId = court.Id,
                StartTime = startLocal,
                EndTime = endLocal,
                IsMember = false // Memberships arrive in Phase 2; the customer will decide this later.
            },
            cancellationToken);

        if (!quoteResult.Succeeded) {
            return CopyFailure<PriceQuoteDto, BookingDto>(quoteResult);
        }

        var quote = quoteResult.Value!;

        for (var attempt = 1; attempt <= MaxSaveAttempts; attempt++) {
            var lastNumber = await _dbContext.Bookings
                .Where(item => item.OrganizationId == court.OrganizationId)
                .MaxAsync(item => (int?)item.BookingNumber, cancellationToken) ?? 0;

            var number = lastNumber + 1;

            var booking = new Booking {
                // Taken from the court, never from the request.
                OrganizationId = court.OrganizationId,
                BookingNumber = number,
                BookingCode = FormatCode(number),
                BranchId = court.BranchId,
                CourtId = court.Id,
                CustomerId = customer.Id,
                StartTimeUtc = period.StartUtc,
                EndTimeUtc = period.EndUtc,
                TimeZoneId = court.Branch.TimeZoneId,
                Status = BookingStatus.Confirmed,
                Source = request.Source,
                CurrencyCode = quote.CurrencyCode,
                TotalAmount = quote.TotalAmount,
                IsMemberRate = quote.IsMember,
                Notes = Clean(request.Notes),
                CreatedByUserId = _currentUser.UserId
            };

            AddPriceLines(booking, quote, period.TimeZone);

            foreach (var slot in BuildSlots(booking.OrganizationId, court.Id, period.StartUtc, period.EndUtc)) {
                booking.Slots.Add(slot);
            }
            _dbContext.Bookings.Add(booking);

            try {
                // One SaveChanges = one database transaction: booking, price lines and slots
                // are saved together or not at all. The unique index on the slots rejects a
                // second booking of the same court and time, even for simultaneous requests.
                await _dbContext.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("Booking {BookingCode} created for court {CourtId}.", booking.BookingCode, court.Id);
                return await GetBookingAsync(booking.Id, cancellationToken);
            }
            catch (DbUpdateException exception) {
                _dbContext.ChangeTracker.Clear();
                _logger.LogWarning(exception, "Booking save failed on attempt {Attempt} (number {Number}).", attempt, number);
                // Someone else took the court in the meantime: report it. Otherwise it was
                // only a booking-number clash, so loop and try the next number.
                if (await IsCourtOccupiedAsync(court.Id, period.StartUtc, period.EndUtc, null, cancellationToken)) {
                    return Result<BookingDto>.Conflict(CourtTakenMessage);
                }
            }
        }

        return Result<BookingDto>.Conflict("The booking could not be saved. Please try again.");
    }

    // ------------------------------------------------------------------ edit / reschedule

    public async Task<Result<BookingDto>> UpdateBookingAsync(Guid bookingId, UpdateBookingRequest request, CancellationToken cancellationToken) {
        var booking = await FindTrackedAsync(bookingId, cancellationToken);
        if (booking is null) {
            return Result<BookingDto>.NotFound("Booking not found.");
        }
        if (IsFinal(booking.Status)) {
            return Result<BookingDto>.Invalid(
                $"A {booking.Status} booking can no longer be edited.");
        }
        booking.Notes = Clean(request.Notes);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetBookingAsync(booking.Id, cancellationToken);
    }

    public async Task<Result<BookingDto>> RescheduleBookingAsync(Guid bookingId, RescheduleBookingRequest request, CancellationToken cancellationToken) {
        if (request.StartTime is null || request.EndTime is null) {
            return Result<BookingDto>.Invalid("StartTime and EndTime are required.");
        }
        var booking = await _dbContext.Bookings.Include(item => item.PriceLines).FirstOrDefaultAsync(item => item.Id == bookingId, cancellationToken);
        if (booking is null) {
            return Result<BookingDto>.NotFound("Booking not found.");
        }
        if (booking.Status != BookingStatus.Pending && booking.Status != BookingStatus.Confirmed) {
            return Result<BookingDto>.Invalid($"Only pending or confirmed bookings can be rescheduled. This booking is {booking.Status}.");
        }
        var targetCourtId = request.CourtId ?? booking.CourtId;
        var court = await _dbContext.Courts
            .AsNoTracking()
            .Include(item => item.Branch)
            .FirstOrDefaultAsync(item => item.Id == targetCourtId && item.BranchId == booking.BranchId, cancellationToken);
        if (court is null) {
            return Result<BookingDto>.NotFound("Court not found in this booking's branch.");
        }
        var courtError = CheckCourtIsBookable(court);
        if (courtError is not null) {
            return Result<BookingDto>.Invalid(courtError);
        }
        var startLocal = DateTime.SpecifyKind(request.StartTime.Value, DateTimeKind.Unspecified);
        var endLocal = DateTime.SpecifyKind(request.EndTime.Value, DateTimeKind.Unspecified);
        var (period, errors) = await ValidatePeriodAsync(court.Branch, startLocal, endLocal, cancellationToken);
        if (period is null) {
            return Result<BookingDto>.Invalid(errors.ToArray());
        }
        // Ignore the booking's own current slots, otherwise moving it by 30 minutes would clash with itself.
        if (await IsCourtOccupiedAsync(court.Id, period.StartUtc, period.EndUtc, booking.Id, cancellationToken)) {
            return Result<BookingDto>.Conflict(CourtTakenMessage);
        }
        // The new price uses the rates that are active now.
        var quoteResult = await _pricingService.GetQuoteAsync(
            new PriceQuoteRequest {
                CourtId = court.Id,
                StartTime = startLocal,
                EndTime = endLocal,
                IsMember = booking.IsMemberRate
            },
            cancellationToken);

        if (!quoteResult.Succeeded) {
            return CopyFailure<PriceQuoteDto, BookingDto>(quoteResult);
        }

        var quote = quoteResult.Value!;
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try {
            // Step 1: release the old slots.
            var oldSlots = await _dbContext.BookingSlots.Where(slot => slot.BookingId == booking.Id).ToListAsync(cancellationToken);
            _dbContext.BookingSlots.RemoveRange(oldSlots);
            await _dbContext.SaveChangesAsync(cancellationToken);
            // Step 2: take the new slots and update the booking. If the court was taken in
            // the meantime, the unique index fails here and everything is rolled back.
            _dbContext.BookingPriceLines.RemoveRange(booking.PriceLines.ToList());

            booking.CourtId = court.Id;
            booking.StartTimeUtc = period.StartUtc;
            booking.EndTimeUtc = period.EndUtc;
            booking.TimeZoneId = court.Branch.TimeZoneId;
            booking.CurrencyCode = quote.CurrencyCode;
            booking.TotalAmount = quote.TotalAmount;

            AddPriceLines(booking, quote, period.TimeZone);

            foreach (var slot in BuildSlots(booking.OrganizationId, court.Id, period.StartUtc, period.EndUtc)) {
                slot.BookingId = booking.Id;
                _dbContext.BookingSlots.Add(slot);
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) {
            await transaction.RollbackAsync(cancellationToken);
            _dbContext.ChangeTracker.Clear();

            _logger.LogWarning(exception, "Reschedule of booking {BookingId} failed.", bookingId);
            return Result<BookingDto>.Conflict(CourtTakenMessage);
        }
        return await GetBookingAsync(booking.Id, cancellationToken);
    }

    // ------------------------------------------------------------------ status changes

    public async Task<Result<BookingDto>> ConfirmBookingAsync(Guid bookingId, CancellationToken cancellationToken) {
        var booking = await FindTrackedAsync(bookingId, cancellationToken);
        if (booking is null) {
            return Result<BookingDto>.NotFound("Booking not found.");
        }
        if (booking.Status != BookingStatus.Pending) {
            return Result<BookingDto>.Invalid($"Only pending bookings can be confirmed. This booking is {booking.Status}.");
        }
        booking.Status = BookingStatus.Confirmed;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetBookingAsync(booking.Id, cancellationToken);
    }

    public async Task<Result<BookingDto>> CheckInAsync(Guid bookingId, CancellationToken cancellationToken) {
        var booking = await FindTrackedAsync(bookingId, cancellationToken);
        if (booking is null) {
            return Result<BookingDto>.NotFound("Booking not found.");
        }
        if (booking.Status != BookingStatus.Confirmed) {
            return Result<BookingDto>.Invalid($"Only confirmed bookings can be checked in. This booking is {booking.Status}.");
        }

        var now = Now();
        if (now >= booking.EndTimeUtc) {
            return Result<BookingDto>.Invalid("This booking has already ended.");
        }

        if (now < booking.StartTimeUtc.AddMinutes(-CheckInEarlyMinutes)) {
            return Result<BookingDto>.Invalid($"Check-in opens {CheckInEarlyMinutes} minutes before the start time.");
        }
        booking.Status = BookingStatus.CheckedIn;
        booking.CheckedInAtUtc = now;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetBookingAsync(booking.Id, cancellationToken);
    }

    public async Task<Result<BookingDto>> CheckOutAsync(Guid bookingId, CancellationToken cancellationToken) {
        var booking = await FindTrackedAsync(bookingId, cancellationToken);
        if (booking is null) {
            return Result<BookingDto>.NotFound("Booking not found.");
        }
        if (booking.Status != BookingStatus.CheckedIn) {
            return Result<BookingDto>.Invalid($"Only checked-in bookings can be checked out. This booking is {booking.Status}.");
        }
        booking.Status = BookingStatus.Completed;
        booking.CheckedOutAtUtc = Now();
        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetBookingAsync(booking.Id, cancellationToken);
    }

    public async Task<Result<BookingDto>> MarkNoShowAsync(Guid bookingId, CancellationToken cancellationToken) {
        var booking = await FindTrackedAsync(bookingId, cancellationToken);
        if (booking is null) {
            return Result<BookingDto>.NotFound("Booking not found.");
        }
        if (booking.Status != BookingStatus.Confirmed) {
            return Result<BookingDto>.Invalid($"Only confirmed bookings can be marked as no-show. This booking is {booking.Status}.");
        }
        if (Now() < booking.StartTimeUtc) {
            return Result<BookingDto>.Invalid("A booking can only be marked as no-show after its start time.");
        }
        booking.Status = BookingStatus.NoShow;
        await ReleaseSlotsAsync(booking.Id, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetBookingAsync(booking.Id, cancellationToken);
    }

    public async Task<Result<BookingDto>> CancelBookingAsync(Guid bookingId, CancelBookingRequest request, CancellationToken cancellationToken) {
        var booking = await FindTrackedAsync(bookingId, cancellationToken);
        if (booking is null) {
            return Result<BookingDto>.NotFound("Booking not found.");
        }
        if (booking.Status != BookingStatus.Pending && booking.Status != BookingStatus.Confirmed) {
            return Result<BookingDto>.Invalid($"Only pending or confirmed bookings can be cancelled. This booking is {booking.Status}.");
        }
        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAtUtc = Now();
        booking.CancellationReason = Clean(request.Reason);
        // Cancelling releases the court right away.
        await ReleaseSlotsAsync(booking.Id, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetBookingAsync(booking.Id, cancellationToken);
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>Fills AmountPaid, BalanceDue, PaymentStatus and RefundDueAmount from the payments.</summary>
    private async Task ApplyPaymentSummariesAsync(IReadOnlyCollection<BookingSummaryDto> bookings, CancellationToken cancellationToken) {
        if (bookings.Count == 0) {
            return;
        }

        var totals = await PaymentTotals.LoadAsync(_dbContext, bookings.Select(booking => booking.Id).ToList(), cancellationToken);

        foreach (var booking in bookings) {
            totals.TryGetValue(booking.Id, out var amounts);

            var summary = BookingPaymentCalculator.Calculate(
                booking.Status,
                booking.TotalAmount,
                amounts.GrossPaid,
                amounts.Refunded);

            booking.AmountPaid = summary.AmountPaid;
            booking.BalanceDue = summary.BalanceDue;
            booking.PaymentStatus = summary.PaymentStatus;
            booking.RefundDueAmount = summary.RefundDueAmount;
        }
    }

    private DateTime Now() {
        return _timeProvider.GetUtcNow().UtcDateTime;
    }

    private Task<Booking?> FindTrackedAsync(Guid bookingId, CancellationToken cancellationToken) {
        return _dbContext.Bookings.FirstOrDefaultAsync(item => item.Id == bookingId, cancellationToken);
    }

    private static bool IsFinal(BookingStatus status) {
        return status == BookingStatus.Completed
            || status == BookingStatus.Cancelled
            || status == BookingStatus.NoShow;
    }

    private static string? CheckCourtIsBookable(Court court) {
        if (!court.Branch.IsActive) {
            return "The branch is inactive.";
        }
        if (court.Status != CourtStatus.Available) {
            return $"Court '{court.Name}' is not available for booking (status: {court.Status}).";
        }
        return null;
    }

    private async Task ReleaseSlotsAsync(Guid bookingId, CancellationToken cancellationToken) {
        var slots = await _dbContext.BookingSlots.Where(slot => slot.BookingId == bookingId).ToListAsync(cancellationToken);
        _dbContext.BookingSlots.RemoveRange(slots);
    }

    /// <summary>Friendly pre-check. The unique index on the slots is the real guarantee.</summary>
    private Task<bool> IsCourtOccupiedAsync(Guid courtId, DateTime startUtc, DateTime endUtc, Guid? excludeBookingId, CancellationToken cancellationToken) {
        var query = _dbContext.BookingSlots.AsNoTracking().Where(slot => slot.CourtId == courtId && slot.SlotStartUtc >= startUtc && slot.SlotStartUtc < endUtc);
        if (excludeBookingId.HasValue) {
            var excludedId = excludeBookingId.Value;
            query = query.Where(slot => slot.BookingId != excludedId);
        }
        return query.AnyAsync(cancellationToken);
    }

    private static List<BookingSlot> BuildSlots(Guid organizationId, Guid courtId, DateTime startUtc, DateTime endUtc) {
        var slots = new List<BookingSlot>();
        // Always created in ascending order so two overlapping requests lock the same
        // slot first and never deadlock each other.
        for (var slotStart = startUtc; slotStart < endUtc; slotStart = slotStart.AddMinutes(RateSchedule.SliceMinutes)) {
            slots.Add(new BookingSlot {
                OrganizationId = organizationId,
                CourtId = courtId,
                SlotStartUtc = slotStart
            });
        }
        return slots;
    }

    private static void AddPriceLines(Booking booking, PriceQuoteDto quote, TimeZoneInfo timeZone) {
        foreach (var line in quote.Lines) {
            booking.PriceLines.Add(new BookingPriceLine {
                OrganizationId = booking.OrganizationId,
                RateId = line.RateId,
                RateName = line.RateName,
                HourlyRate = line.HourlyRate,
                StartTimeUtc = BranchTime.ToUtc(line.StartTime, timeZone),
                EndTimeUtc = BranchTime.ToUtc(line.EndTime, timeZone),
                Minutes = line.Minutes,
                Amount = line.Amount
            });
        }
    }

    private sealed class BookingPeriod {
        public required TimeZoneInfo TimeZone { get; init; }
        public required DateTime StartUtc { get; init; }
        public required DateTime EndUtc { get; init; }
    }

    /// <summary>
    /// A booking must: be on 30-minute marks, last at most 8 hours, start and end on the
    /// same day, fit inside the branch's operating hours for that day, and not start in the past.
    /// </summary>
    private async Task<(BookingPeriod? Period, List<string> Errors)> ValidatePeriodAsync(Branch branch, DateTime startLocal, DateTime endLocal, CancellationToken cancellationToken) {
        var errors = new List<string>();
        var sliceTicks = TimeSpan.FromMinutes(RateSchedule.SliceMinutes).Ticks;
        if (startLocal.Ticks % sliceTicks != 0 || endLocal.Ticks % sliceTicks != 0) {
            errors.Add($"Start and end times must fall on {RateSchedule.SliceMinutes}-minute marks (for example 16:00 or 16:30).");
        }
        if (endLocal <= startLocal) {
            errors.Add("EndTime must be later than StartTime.");
        }
        else if (endLocal - startLocal > TimeSpan.FromHours(MaxBookingHours)) {
            errors.Add($"A booking can last at most {MaxBookingHours} hours.");
        }
        if (errors.Count > 0) {
            return (null, errors);
        }
        var endsAtMidnight = endLocal.TimeOfDay == TimeSpan.Zero && endLocal.Date == startLocal.Date.AddDays(1);
        if (endLocal.Date != startLocal.Date && !endsAtMidnight) {
            errors.Add("A booking must start and end on the same day.");
            return (null, errors);
        }
        var timeZone = BranchTime.FindTimeZone(branch.TimeZoneId);
        if (timeZone is null) {
            errors.Add($"The branch time zone '{branch.TimeZoneId}' is not recognized.");
            return (null, errors);
        }
        var day = startLocal.DayOfWeek;
        var hours = await _dbContext.OperatingHours.AsNoTracking().FirstOrDefaultAsync(item => item.BranchId == branch.Id && item.DayOfWeek == day, cancellationToken);
        if (hours is null) {
            errors.Add($"Operating hours are not set for {day}. Set the branch's operating hours first.");
        }
        else if (hours.IsClosed) {
            errors.Add($"The branch is closed on {day}.");
        }
        else if (hours.OpenTime is null || hours.CloseTime is null) {
            errors.Add($"Operating hours for {day} are incomplete.");
        }
        else {
            var openMinutes = RateSchedule.StartMinutes(hours.OpenTime.Value);
            var closeMinutes = BranchTime.ClosingMinutes(hours.CloseTime.Value);
            var startMinutes = startLocal.Hour * 60 + startLocal.Minute;
            var endMinutes = endsAtMidnight ? 24 * 60 : endLocal.Hour * 60 + endLocal.Minute;
            if (startMinutes < openMinutes || endMinutes > closeMinutes) {
                errors.Add($"The branch is open {hours.OpenTime.Value:HH:mm} to {hours.CloseTime.Value:HH:mm} on {day}.");
            }
        }
        var startUtc = BranchTime.ToUtc(startLocal, timeZone);
        var endUtc = BranchTime.ToUtc(endLocal, timeZone);

        if (startUtc < Now().AddMinutes(-RateSchedule.SliceMinutes)) {
            errors.Add("The start time is in the past.");
        }
        if (errors.Count > 0) {
            return (null, errors);
        }
        return (new BookingPeriod { 
            TimeZone = timeZone,
            StartUtc = startUtc,
            EndUtc = endUtc
        }, errors);
    }

    private static Result<TTarget> CopyFailure<TSource, TTarget>(Result<TSource> source) {
        var message = source.Errors.FirstOrDefault() ?? "The request failed.";
        switch (source.Status) {
            case ResultStatus.NotFound:
                return Result<TTarget>.NotFound(message);

            case ResultStatus.Conflict:
                return Result<TTarget>.Conflict(message);

            case ResultStatus.Unauthorized:
                return Result<TTarget>.Unauthorized(message);

            default:
                return Result<TTarget>.Invalid(source.Errors.ToArray());
        }
    }

    private static string FormatCode(int number) {
        return $"B-{number:D6}";
    }

    private static string? Clean(string? value) {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    // ------------------------------------------------------------------ mapping

    private static T MapSummary<T>(Booking booking, T dto) where T : BookingSummaryDto {
        var timeZone = BranchTime.FindTimeZone(booking.TimeZoneId) ?? TimeZoneInfo.Utc;
        dto.Id = booking.Id;
        dto.BookingCode = booking.BookingCode;
        dto.BranchId = booking.BranchId;
        dto.BranchName = booking.Branch.Name;
        dto.CourtId = booking.CourtId;
        dto.CourtName = booking.Court.Name;
        dto.CustomerId = booking.CustomerId;
        dto.CustomerCode = booking.Customer.CustomerCode;
        dto.CustomerName = $"{booking.Customer.FirstName} {booking.Customer.LastName}";
        dto.StartTime = BranchTime.ToLocal(booking.StartTimeUtc, timeZone);
        dto.EndTime = BranchTime.ToLocal(booking.EndTimeUtc, timeZone);
        dto.TimeZoneId = booking.TimeZoneId;
        dto.StartTimeUtc = booking.StartTimeUtc;
        dto.EndTimeUtc = booking.EndTimeUtc;
        dto.Status = booking.Status;
        dto.Source = booking.Source;
        dto.CurrencyCode = booking.CurrencyCode;
        dto.TotalAmount = booking.TotalAmount;
        dto.IsMemberRate = booking.IsMemberRate;

        return dto;
    }

    private static BookingDto MapDetail(Booking booking) {
        var timeZone = BranchTime.FindTimeZone(booking.TimeZoneId) ?? TimeZoneInfo.Utc;
        var dto = MapSummary(booking, new BookingDto());
        dto.Notes = booking.Notes;
        dto.CheckedInAtUtc = booking.CheckedInAtUtc;
        dto.CheckedOutAtUtc = booking.CheckedOutAtUtc;
        dto.CancelledAtUtc = booking.CancelledAtUtc;
        dto.CancellationReason = booking.CancellationReason;
        dto.CreatedAtUtc = booking.CreatedAtUtc;

        dto.PriceLines = booking.PriceLines
            .OrderBy(line => line.StartTimeUtc)
            .Select(line => new BookingPriceLineDto {
                RateName = line.RateName,
                HourlyRate = line.HourlyRate,
                StartTime = BranchTime.ToLocal(line.StartTimeUtc, timeZone),
                EndTime = BranchTime.ToLocal(line.EndTimeUtc, timeZone),
                Minutes = line.Minutes,
                Amount = line.Amount
            })
            .ToList();

        return dto;
    }
}