using PickleballSystem.Domain.Entities;

namespace PickleballSystem.Domain.Common;

/// <summary>
/// Base class for every record that belongs to one organization (tenant).
/// The DbContext automatically filters reads and guards writes using OrganizationId.
/// Any new tenant-owned entity MUST inherit from this class.
/// </summary>
public abstract class TenantEntity : BaseEntity {
    public Guid OrganizationId { get; set; }

    public Organization Organization { get; set; } = null!;
}
