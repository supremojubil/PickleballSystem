using PickleballSystem.Domain.Common;

namespace PickleballSystem.Domain.Entities;

/// <summary>
/// Records that a staff member works at a branch. UserId points to the Identity user
/// (the foreign key is configured in Infrastructure, because the Domain project does not
/// know about Identity). Assignments are recorded for now; restricting staff to the data of
/// their assigned branches is a later enhancement.
/// </summary>
public class StaffBranchAssignment : TenantEntity {
    public Guid UserId { get; set; }

    public Guid BranchId { get; set; }

    public Branch Branch { get; set; } = null!;
}
