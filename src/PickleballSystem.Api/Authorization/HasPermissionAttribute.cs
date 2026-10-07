using Microsoft.AspNetCore.Authorization;

namespace PickleballSystem.Api.Authorization;

/// <summary>
/// Usage: [HasPermission(Permissions.Booking.Create)]
/// Enforced on the server for every request, independent of what the UI shows.
/// </summary>
public class HasPermissionAttribute : AuthorizeAttribute
{
    public const string PolicyPrefix = "Permission:";

    public HasPermissionAttribute(string permission)
    {
        Policy = PolicyPrefix + permission;
    }
}
