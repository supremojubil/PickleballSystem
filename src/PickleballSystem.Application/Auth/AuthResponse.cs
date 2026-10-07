namespace PickleballSystem.Application.Auth;

public class AuthResponse
{
    public string AccessToken { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }

    public AuthUserDto User { get; set; } = new AuthUserDto();
}

public class AuthUserDto
{
    public Guid UserId { get; set; }

    public string Email { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public Guid? OrganizationId { get; set; }

    public List<string> Roles { get; set; } = new List<string>();

    public List<string> Permissions { get; set; } = new List<string>();
}
