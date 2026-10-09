using Microsoft.AspNetCore.Identity;

namespace PickleballSystem.Infrastructure.Identity;

public class ApplicationUser : IdentityUser<Guid> {
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// The organization this user belongs to. Null only for system administrators.
    /// </summary>
    public Guid? OrganizationId { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
