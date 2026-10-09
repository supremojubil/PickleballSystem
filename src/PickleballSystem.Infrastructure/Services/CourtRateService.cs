using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Common;
using PickleballSystem.Application.CourtRates;
using PickleballSystem.Domain.Common;
using PickleballSystem.Domain.Entities;
using PickleballSystem.Infrastructure.Persistence;

namespace PickleballSystem.Infrastructure.Services;

public class CourtRateService : ICourtRateService
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<CourtRateService> _logger;

    public CourtRateService(AppDbContext dbContext, ILogger<CourtRateService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<IReadOnlyList<CourtRateDto>> GetRatesAsync(
        Guid? branchId,
        Guid? courtId,
        bool includeInactive,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.CourtRates.AsNoTracking();

        if (branchId.HasValue)
        {
            query = query.Where(rate => rate.BranchId == branchId.Value);
        }

        if (courtId.HasValue)
        {
            query = query.Where(rate => rate.CourtId == courtId.Value);
        }

        if (!includeInactive)
        {
            query = query.Where(rate => rate.IsActive);
        }

        var rates = await query
            .OrderByDescending(rate => rate.Priority)
            .ThenBy(rate => rate.Name)
            .ToListAsync(cancellationToken);

        return rates.Select(ToDto).ToList();
    }

    public async Task<Result<CourtRateDto>> GetRateAsync(
        Guid rateId,
        CancellationToken cancellationToken)
    {
        var rate = await _dbContext.CourtRates
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == rateId, cancellationToken);

        if (rate is null)
        {
            return Result<CourtRateDto>.NotFound("Rate not found.");
        }

        return Result<CourtRateDto>.Ok(ToDto(rate));
    }

    public async Task<Result<CourtRateDto>> CreateRateAsync(
        CreateCourtRateRequest request,
        CancellationToken cancellationToken)
    {
        // The tenant query filter hides branches/courts of other organizations.
        var branch = await _dbContext.Branches
            .FirstOrDefaultAsync(item => item.Id == request.BranchId, cancellationToken);

        if (branch is null)
        {
            return Result<CourtRateDto>.NotFound("Branch not found.");
        }

        if (!branch.IsActive)
        {
            return Result<CourtRateDto>.Invalid("Rates cannot be added to an inactive branch.");
        }

        var courtError = await CheckCourtScopeAsync(request.CourtId, branch.Id, cancellationToken);
        if (courtError is not null)
        {
            return Result<CourtRateDto>.NotFound(courtError);
        }

        var errors = ValidateInput(request);
        if (errors.Count > 0)
        {
            return Result<CourtRateDto>.Invalid(errors.ToArray());
        }

        var rate = new CourtRate
        {
            // Taken from the branch, never from the request.
            OrganizationId = branch.OrganizationId,
            BranchId = branch.Id,
            IsActive = true
        };

        Apply(rate, request);

        var overlap = await FindOverlappingRateAsync(rate, Guid.Empty, cancellationToken);
        if (overlap is not null)
        {
            return Result<CourtRateDto>.Conflict(BuildOverlapMessage(overlap));
        }

        _dbContext.CourtRates.Add(rate);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Court rate {RateId} ({Name}) created.", rate.Id, rate.Name);

        return Result<CourtRateDto>.Ok(ToDto(rate));
    }

    public async Task<Result<CourtRateDto>> UpdateRateAsync(
        Guid rateId,
        UpdateCourtRateRequest request,
        CancellationToken cancellationToken)
    {
        var rate = await _dbContext.CourtRates
            .FirstOrDefaultAsync(item => item.Id == rateId, cancellationToken);

        if (rate is null)
        {
            return Result<CourtRateDto>.NotFound("Rate not found.");
        }

        var courtError = await CheckCourtScopeAsync(request.CourtId, rate.BranchId, cancellationToken);
        if (courtError is not null)
        {
            return Result<CourtRateDto>.NotFound(courtError);
        }

        var errors = ValidateInput(request);
        if (errors.Count > 0)
        {
            return Result<CourtRateDto>.Invalid(errors.ToArray());
        }

        Apply(rate, request);
        rate.IsActive = request.IsActive;

        if (rate.IsActive)
        {
            var overlap = await FindOverlappingRateAsync(rate, rate.Id, cancellationToken);
            if (overlap is not null)
            {
                return Result<CourtRateDto>.Conflict(BuildOverlapMessage(overlap));
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Court rate {RateId} ({Name}) updated.", rate.Id, rate.Name);

        return Result<CourtRateDto>.Ok(ToDto(rate));
    }

    private async Task<string?> CheckCourtScopeAsync(
        Guid? courtId,
        Guid branchId,
        CancellationToken cancellationToken)
    {
        if (!courtId.HasValue)
        {
            return null;
        }

        var courtExists = await _dbContext.Courts
            .AnyAsync(court => court.Id == courtId.Value && court.BranchId == branchId, cancellationToken);

        return courtExists ? null : "Court not found in this branch.";
    }

    private static List<string> ValidateInput(CourtRateRequestBase request)
    {
        var errors = new List<string>();

        if (request.HourlyRate is null || request.StartTime is null || request.EndTime is null)
        {
            errors.Add("HourlyRate, StartTime and EndTime are required.");
            return errors;
        }

        if (decimal.Round(request.HourlyRate.Value, 2) != request.HourlyRate.Value)
        {
            errors.Add("HourlyRate can have at most 2 decimal places.");
        }

        var startTime = request.StartTime.Value;
        var endTime = request.EndTime.Value;

        if (startTime.Ticks % TimeSpan.TicksPerMinute != 0 || endTime.Ticks % TimeSpan.TicksPerMinute != 0)
        {
            errors.Add("Times must be whole minutes.");
        }

        var startMinutes = RateSchedule.StartMinutes(startTime);
        var endMinutes = RateSchedule.EndMinutes(endTime);

        if (startMinutes % RateSchedule.SliceMinutes != 0 || endMinutes % RateSchedule.SliceMinutes != 0)
        {
            errors.Add(
                $"Start and end times must fall on {RateSchedule.SliceMinutes}-minute marks (for example 08:00 or 16:30).");
        }

        if (startMinutes >= endMinutes)
        {
            errors.Add(
                "Start time must be earlier than end time. Use 00:00 as the end time for the end of the day, and split overnight rates into two rules.");
        }

        if (!request.IsHolidayRate)
        {
            if (request.DaysOfWeek.Count == 0)
            {
                errors.Add("Select at least one day of the week, or mark the rate as a holiday rate.");
            }

            if (request.DaysOfWeek.Any(day => !Enum.IsDefined(typeof(DayOfWeek), day)))
            {
                errors.Add("DaysOfWeek contains an invalid day.");
            }
        }

        if (request.EffectiveFrom.HasValue
            && request.EffectiveTo.HasValue
            && request.EffectiveFrom.Value > request.EffectiveTo.Value)
        {
            errors.Add("EffectiveFrom must not be later than EffectiveTo.");
        }

        return errors;
    }

    private static void Apply(CourtRate rate, CourtRateRequestBase request)
    {
        rate.CourtId = request.CourtId;
        rate.Name = request.Name.Trim();
        rate.Audience = request.Audience;
        rate.IsHolidayRate = request.IsHolidayRate;
        rate.DaysOfWeekMask = request.IsHolidayRate
            ? 0
            : RateSchedule.ToDayMask(request.DaysOfWeek.Distinct());
        rate.StartTime = new TimeOnly(request.StartTime!.Value.Hour, request.StartTime.Value.Minute);
        rate.EndTime = new TimeOnly(request.EndTime!.Value.Hour, request.EndTime.Value.Minute);
        rate.HourlyRate = request.HourlyRate!.Value;
        rate.Priority = request.Priority;
        rate.EffectiveFrom = request.EffectiveFrom;
        rate.EffectiveTo = request.EffectiveTo;
    }

    /// <summary>
    /// Two active rules with the same scope (branch, court, audience, holiday flag) AND the
    /// same priority must not overlap in days, time and dates. Otherwise the winner would be
    /// arbitrary and prices unpredictable. Use a different priority to make one win on purpose.
    /// </summary>
    private async Task<CourtRate?> FindOverlappingRateAsync(
        CourtRate candidate,
        Guid excludeRateId,
        CancellationToken cancellationToken)
    {
        var sameScopeRates = await _dbContext.CourtRates
            .AsNoTracking()
            .Where(rate => rate.BranchId == candidate.BranchId
                && rate.IsActive
                && rate.Id != excludeRateId
                && rate.CourtId == candidate.CourtId
                && rate.Audience == candidate.Audience
                && rate.IsHolidayRate == candidate.IsHolidayRate
                && rate.Priority == candidate.Priority)
            .ToListAsync(cancellationToken);

        return sameScopeRates.FirstOrDefault(rate => Overlaps(candidate, rate));
    }

    private static bool Overlaps(CourtRate first, CourtRate second)
    {
        if (!first.IsHolidayRate && (first.DaysOfWeekMask & second.DaysOfWeekMask) == 0)
        {
            return false;
        }

        var firstFrom = first.EffectiveFrom ?? DateOnly.MinValue;
        var firstTo = first.EffectiveTo ?? DateOnly.MaxValue;
        var secondFrom = second.EffectiveFrom ?? DateOnly.MinValue;
        var secondTo = second.EffectiveTo ?? DateOnly.MaxValue;

        if (firstFrom > secondTo || secondFrom > firstTo)
        {
            return false;
        }

        var firstStart = RateSchedule.StartMinutes(first.StartTime);
        var firstEnd = RateSchedule.EndMinutes(first.EndTime);
        var secondStart = RateSchedule.StartMinutes(second.StartTime);
        var secondEnd = RateSchedule.EndMinutes(second.EndTime);

        return firstStart < secondEnd && secondStart < firstEnd;
    }

    private static string BuildOverlapMessage(CourtRate existing)
    {
        return $"This rate overlaps the existing rate '{existing.Name}' (same court, customer type and priority). "
            + "Change the days/times, or give one of them a different priority.";
    }

    private static CourtRateDto ToDto(CourtRate rate)
    {
        return new CourtRateDto
        {
            Id = rate.Id,
            BranchId = rate.BranchId,
            CourtId = rate.CourtId,
            Name = rate.Name,
            Audience = rate.Audience,
            DaysOfWeek = RateSchedule.ToDays(rate.DaysOfWeekMask),
            IsHolidayRate = rate.IsHolidayRate,
            StartTime = rate.StartTime,
            EndTime = rate.EndTime,
            HourlyRate = rate.HourlyRate,
            Priority = rate.Priority,
            EffectiveFrom = rate.EffectiveFrom,
            EffectiveTo = rate.EffectiveTo,
            IsActive = rate.IsActive
        };
    }
}
