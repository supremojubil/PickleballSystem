using System.ComponentModel.DataAnnotations;
using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Application.Courts;

public class CreateCourtRequest
{
    [Required]
    public Guid BranchId { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [EnumDataType(typeof(CourtType))]
    public CourtType CourtType { get; set; } = CourtType.Standard;

    [EnumDataType(typeof(CourtEnvironment))]
    public CourtEnvironment Environment { get; set; } = CourtEnvironment.Indoor;

    [StringLength(500)]
    public string? Notes { get; set; }
}

public class UpdateCourtRequest
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [EnumDataType(typeof(CourtType))]
    public CourtType CourtType { get; set; }

    [EnumDataType(typeof(CourtEnvironment))]
    public CourtEnvironment Environment { get; set; }

    [EnumDataType(typeof(CourtStatus))]
    public CourtStatus Status { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}
