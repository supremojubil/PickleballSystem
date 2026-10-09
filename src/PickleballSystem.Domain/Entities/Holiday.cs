using PickleballSystem.Domain.Common;

namespace PickleballSystem.Domain.Entities;

public class Holiday : TenantEntity {
    /// <summary>Null means the holiday applies to every branch of the organization.</summary>
    public Guid? BranchId { get; set; }

    public Branch? Branch { get; set; }

    public DateOnly Date { get; set; }

    public string Name { get; set; } = string.Empty;
}
