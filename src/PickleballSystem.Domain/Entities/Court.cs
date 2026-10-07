using PickleballSystem.Domain.Common;
using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Domain.Entities;

public class Court : TenantEntity
{
    public Guid BranchId { get; set; }

    public Branch Branch { get; set; } = null!;

    /// <summary>Unique within the branch.</summary>
    public string Name { get; set; } = string.Empty;

    public CourtType CourtType { get; set; } = CourtType.Standard;

    public CourtEnvironment Environment { get; set; } = CourtEnvironment.Indoor;

    public CourtStatus Status { get; set; } = CourtStatus.Available;

    public string? Notes { get; set; }
}
