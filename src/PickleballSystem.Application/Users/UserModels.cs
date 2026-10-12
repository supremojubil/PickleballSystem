using System.ComponentModel.DataAnnotations;

namespace PickleballSystem.Application.Users;

public class CreateStaffRequest {
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Phone]
    [StringLength(30)]
    public string? PhoneNumber { get; set; }

    /// <summary>OrganizationOwner, Manager, Receptionist, Cashier or Coach.</summary>
    [Required]
    [StringLength(50)]
    public string Role { get; set; } = string.Empty;

    /// <summary>The initial password. The staff member should change it after the first login.</summary>
    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    /// <summary>Branches the staff member works at (optional).</summary>
    public List<Guid> BranchIds { get; set; } = new List<Guid>();
}

public class UpdateStaffRequest {
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Phone]
    [StringLength(30)]
    public string? PhoneNumber { get; set; }

    /// <summary>Staff are deactivated, never deleted, so history stays traceable.</summary>
    public bool IsActive { get; set; } = true;
}

public class SetStaffRoleRequest {
    [Required]
    [StringLength(50)]
    public string Role { get; set; } = string.Empty;
}

public class SetStaffBranchesRequest {
    /// <summary>The complete list of branches. Branches not listed are removed.</summary>
    public List<Guid> BranchIds { get; set; } = new List<Guid>();
}

public class ResetStaffPasswordRequest {
    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string NewPassword { get; set; } = string.Empty;
}

public class ChangePasswordRequest {
    [Required]
    [StringLength(100)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string NewPassword { get; set; } = string.Empty;
}

public class StaffSearchRequest {
    /// <summary>Matches name, email or phone. Several words must all match.</summary>
    [StringLength(100)]
    public string? Search { get; set; }

    [StringLength(50)]
    public string? Role { get; set; }

    public bool? IsActive { get; set; }

    [Range(1, 100000)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 25;
}

public class StaffBranchDto {
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

public class StaffUserDto {
    public Guid Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string? PhoneNumber { get; set; }

    public string? Role { get; set; }

    public bool IsActive { get; set; }

    /// <summary>True while the account is temporarily locked after too many failed logins.</summary>
    public bool IsLockedOut { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public List<StaffBranchDto> Branches { get; set; } = new List<StaffBranchDto>();
}

public class RoleDto {
    public string Name { get; set; } = string.Empty;

    public List<string> Permissions { get; set; } = new List<string>();
}
