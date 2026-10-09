using System.ComponentModel.DataAnnotations;
using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Application.CourtRates;

public abstract class CourtRateRequestBase {
    /// <summary>Leave empty to apply the rate to every court of the branch.</summary>
    public Guid? CourtId { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [EnumDataType(typeof(RateAudience))]
    public RateAudience Audience { get; set; } = RateAudience.Everyone;

    /// <summary>Days the rate applies to. Ignored when IsHolidayRate is true.</summary>
    public List<DayOfWeek> DaysOfWeek { get; set; } = new List<DayOfWeek>();

    /// <summary>When true the rate applies only on holiday dates.</summary>
    public bool IsHolidayRate { get; set; }

    /// <summary>Local branch time on a 30-minute mark, for example 08:00:00.</summary>
    [Required]
    public TimeOnly? StartTime { get; set; }

    /// <summary>Local branch time on a 30-minute mark. 00:00:00 means the end of the day.</summary>
    [Required]
    public TimeOnly? EndTime { get; set; }

    [Required]
    [Range(0.0, 1000000.0)]
    public decimal? HourlyRate { get; set; }

    /// <summary>Higher priority wins when several rules match the same time.</summary>
    [Range(0, 1000)]
    public int Priority { get; set; }

    public DateOnly? EffectiveFrom { get; set; }

    public DateOnly? EffectiveTo { get; set; }
}

public class CreateCourtRateRequest : CourtRateRequestBase {
    [Required]
    public Guid BranchId { get; set; }
}

public class UpdateCourtRateRequest : CourtRateRequestBase {
    /// <summary>Rates are deactivated, never deleted, so price history stays traceable.</summary>
    public bool IsActive { get; set; } = true;
}
