namespace PickleballSystem.Domain.Constants;

/// <summary>Claim names used in the JWT. Kept short to keep the token small.</summary>
public static class AppClaimTypes {
    public const string Subject = "sub";
    public const string Email = "email";
    public const string FullName = "name";
    public const string OrganizationId = "org_id";
    public const string Role = "role";
    public const string Permission = "permission";
    public const string SecurityStamp = "stamp";
}
