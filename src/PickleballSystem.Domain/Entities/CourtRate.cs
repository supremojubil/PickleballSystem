using PickleballSystem.Domain.Common;
using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Domain.Entities;

/// <summary>
/// One pricing rule: "on these days, between these times, this court (or every court
/// of the branch) costs this much per hour". Peak/off-peak, weekday/weekend, holiday
/// and member/non-member prices are all expressed as rules.
///
/// When several rules match the same 30-minute slice, the winner is chosen by:
/// higher Priority, then holiday rule, then court-specific rule, then
/// member/non-member-specific rule.
/// </summary>
public class CourtRate : TenantEntity {
    public Guid BranchId { get; set; }

    public Branch Branch { get; set; } = null!;

    /// <summary>Null means the rule applies to every court of the branch.</summary>
    public Guid? CourtId { get; set; }

    public Court? Court { get; set; }

    public string Name { get; set; } = string.Empty;

    public RateAudience Audience { get; set; } = RateAudience.Everyone;

    /// <summary>Bit mask of days (bit = DayOfWeek). Ignored for holiday rates.</summary>
    public int DaysOfWeekMask { get; set; }

    /// <summary>A holiday rate applies only on the branch's holiday dates, on any weekday.</summary>
    public bool IsHolidayRate { get; set; }

    public TimeOnly StartTime { get; set; }

    /// <summary>00:00 means the end of the day.</summary>
    public TimeOnly EndTime { get; set; }

    public decimal HourlyRate { get; set; }

    public int Priority { get; set; }

    public DateOnly? EffectiveFrom { get; set; }

    public DateOnly? EffectiveTo { get; set; }

    public bool IsActive { get; set; } = true;
}
