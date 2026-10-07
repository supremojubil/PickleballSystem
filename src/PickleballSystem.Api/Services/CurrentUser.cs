using System.Security.Claims;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Domain.Constants;

namespace PickleballSystem.Api.Services;

/// <summary>
/// Reads the identity and tenant from the validated JWT of the current request.
/// The organization is NEVER taken from headers, query strings or request bodies.
/// </summary>
public class CurrentUser : ICurrentUser, ITenantContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? UserId => ParseGuid(Principal?.FindFirst(AppClaimTypes.Subject)?.Value);

    public string? Email => Principal?.FindFirst(AppClaimTypes.Email)?.Value;

    public Guid? OrganizationId => ParseGuid(Principal?.FindFirst(AppClaimTypes.OrganizationId)?.Value);

    public bool IsSystemAdministrator => Principal?.IsInRole(Roles.SystemAdministrator) == true;

    private static Guid? ParseGuid(string? value)
    {
        return Guid.TryParse(value, out var parsed) ? parsed : null;
    }
}
