using System.ComponentModel.DataAnnotations;

namespace PickleballSystem.Application.Auth;

public class RegisterOrganizationRequest {
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string OrganizationName { get; set; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string OwnerFullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Phone]
    [StringLength(30)]
    public string? PhoneNumber { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}
