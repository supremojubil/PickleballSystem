using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Application.Courts;

public class CourtDto {
    public Guid Id { get; set; }

    public Guid BranchId { get; set; }

    public string BranchName { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public CourtType CourtType { get; set; }

    public CourtEnvironment Environment { get; set; }

    public CourtStatus Status { get; set; }

    public string? Notes { get; set; }
}
