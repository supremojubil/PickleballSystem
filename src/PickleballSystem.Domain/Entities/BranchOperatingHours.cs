using PickleballSystem.Domain.Common;

namespace PickleballSystem.Domain.Entities;

/// <summary>
/// Opening hours of a branch for one day of the week (one row per day).
/// Hours are local time in the branch's time zone. A day must open and close on the
/// same calendar day (open &lt; close); overnight hours are not supported yet.
/// </summary>
public class BranchOperatingHours : TenantEntity
{
    public Guid BranchId { get; set; }

    public Branch Branch { get; set; } = null!;

    public DayOfWeek DayOfWeek { get; set; }

    public bool IsClosed { get; set; }

    public TimeOnly? OpenTime { get; set; }

    public TimeOnly? CloseTime { get; set; }
}
