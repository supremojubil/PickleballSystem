using Microsoft.EntityFrameworkCore;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Common;
using PickleballSystem.Application.Pricing;
using PickleballSystem.Domain.Common;
using PickleballSystem.Infrastructure.Persistence;

namespace PickleballSystem.Infrastructure.Services;

/// <summary>
/// Loads the rules and holidays that apply to a court and hands them to the pure
/// RatePriceCalculator. A period that no active rule covers is rejected, so a booking
/// can never be created without a price.
/// </summary>
public class PricingService : IPricingService {
    private const string DefaultCurrencyCode = "PHP";

    private readonly AppDbContext _dbContext;

    public PricingService(AppDbContext dbContext) {
        _dbContext = dbContext;
    }

    public async Task<Result<PriceQuoteDto>> GetQuoteAsync(
        PriceQuoteRequest request,
        CancellationToken cancellationToken) {
        if (request.StartTime is null || request.EndTime is null) {
            return Result<PriceQuoteDto>.Invalid("StartTime and EndTime are required.");
        }

        // The times are branch-local wall-clock times; ignore any time zone kind.
        var startTime = DateTime.SpecifyKind(request.StartTime.Value, DateTimeKind.Unspecified);
        var endTime = DateTime.SpecifyKind(request.EndTime.Value, DateTimeKind.Unspecified);

        var errors = ValidatePeriod(startTime, endTime);
        if (errors.Count > 0) {
            return Result<PriceQuoteDto>.Invalid(errors.ToArray());
        }

        var court = await _dbContext.Courts
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == request.CourtId, cancellationToken);

        if (court is null) {
            return Result<PriceQuoteDto>.NotFound("Court not found.");
        }

        var rules = await _dbContext.CourtRates
            .AsNoTracking()
            .Where(rate => rate.BranchId == court.BranchId
                && rate.IsActive
                && (rate.CourtId == null || rate.CourtId == court.Id))
            .ToListAsync(cancellationToken);

        var firstDate = DateOnly.FromDateTime(startTime);
        var lastDate = DateOnly.FromDateTime(endTime);

        var holidayDates = await _dbContext.Holidays
            .AsNoTracking()
            .Where(holiday => (holiday.BranchId == null || holiday.BranchId == court.BranchId)
                && holiday.Date >= firstDate
                && holiday.Date <= lastDate)
            .Select(holiday => holiday.Date)
            .ToListAsync(cancellationToken);

        var calculation = RatePriceCalculator.Calculate(
            rules,
            holidayDates.ToHashSet(),
            court.BranchId,
            court.Id,
            request.IsMember,
            startTime,
            endTime);

        if (calculation.UncoveredPeriods.Count > 0) {
            var messages = calculation.UncoveredPeriods
                .Select(period => $"No active rate covers {Describe(period)}.")
                .ToArray();

            return Result<PriceQuoteDto>.Invalid(messages);
        }

        var currencyCode = await _dbContext.Organizations
            .AsNoTracking()
            .Where(organization => organization.Id == court.OrganizationId)
            .Select(organization => organization.CurrencyCode)
            .FirstOrDefaultAsync(cancellationToken);

        var quote = new PriceQuoteDto {
            CourtId = court.Id,
            BranchId = court.BranchId,
            CurrencyCode = currencyCode ?? DefaultCurrencyCode,
            StartTime = startTime,
            EndTime = endTime,
            IsMember = request.IsMember,
            Lines = calculation.Segments
                .Select(segment => new PriceQuoteLineDto {
                    RateId = segment.RateId,
                    RateName = segment.RateName,
                    HourlyRate = segment.HourlyRate,
                    StartTime = segment.StartTime,
                    EndTime = segment.EndTime,
                    Minutes = segment.Minutes,
                    Amount = segment.Amount
                })
                .ToList(),
            TotalAmount = calculation.TotalAmount
        };

        return Result<PriceQuoteDto>.Ok(quote);
    }

    private static List<string> ValidatePeriod(DateTime startTime, DateTime endTime) {
        var errors = new List<string>();
        var sliceTicks = TimeSpan.FromMinutes(RateSchedule.SliceMinutes).Ticks;

        if (startTime.Ticks % sliceTicks != 0 || endTime.Ticks % sliceTicks != 0) {
            errors.Add($"Start and end times must fall on {RateSchedule.SliceMinutes}-minute marks (for example 16:00 or 16:30).");
        }

        if (endTime <= startTime) {
            errors.Add("EndTime must be later than StartTime.");
        }
        else if (endTime - startTime > TimeSpan.FromHours(24)) {
            errors.Add("A quote can cover at most 24 hours.");
        }

        return errors;
    }

    private static string Describe(UncoveredPeriod period) {
        var sameDay = period.StartTime.Date == period.EndTime.Date;

        return sameDay
            ? $"{period.StartTime:yyyy-MM-dd HH:mm} to {period.EndTime:HH:mm}"
            : $"{period.StartTime:yyyy-MM-dd HH:mm} to {period.EndTime:yyyy-MM-dd HH:mm}";
    }
}
