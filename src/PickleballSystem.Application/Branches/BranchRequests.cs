using System.ComponentModel.DataAnnotations;

namespace PickleballSystem.Application.Branches;

public class CreateBranchRequest {
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Short code, unique within the organization. Stored in upper case.</summary>
    [Required]
    [StringLength(20, MinimumLength = 2)]
    [RegularExpression("^[A-Za-z0-9-]+$", ErrorMessage = "Code may contain only letters, digits and hyphens.")]
    public string Code { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Address { get; set; }

    [Phone]
    [StringLength(30)]
    public string? ContactPhone { get; set; }

    /// <summary>IANA time zone id such as Asia/Manila. Defaults to Asia/Manila when omitted.</summary>
    [StringLength(64)]
    public string? TimeZoneId { get; set; }
}

public class UpdateBranchRequest {
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(20, MinimumLength = 2)]
    [RegularExpression("^[A-Za-z0-9-]+$", ErrorMessage = "Code may contain only letters, digits and hyphens.")]
    public string Code { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Address { get; set; }

    [Phone]
    [StringLength(30)]
    public string? ContactPhone { get; set; }

    [Required]
    [StringLength(64)]
    public string TimeZoneId { get; set; } = string.Empty;

    /// <summary>Branches are deactivated, never deleted, so history stays traceable.</summary>
    public bool IsActive { get; set; } = true;
}
