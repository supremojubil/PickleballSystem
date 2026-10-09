using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Application.CourtRates;

public class CourtRateDto {
    public Guid Id { get; set; }

    public Guid BranchId { get; set; }

    public Guid? CourtId { get; set; }

    public string Name { get; set; } = string.Empty;

    public RateAudience Audience { get; set; }

    public List<DayOfWeek> DaysOfWeek { get; set; } = new List<DayOfWeek>();

    public bool IsHolidayRate { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public decimal HourlyRate { get; set; }

    public int Priority { get; set; }

    public DateOnly? EffectiveFrom { get; set; }

    public DateOnly? EffectiveTo { get; set; }

    public bool IsActive { get; set; }
}
