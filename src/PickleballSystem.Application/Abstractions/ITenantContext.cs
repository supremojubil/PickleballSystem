namespace PickleballSystem.Application.Abstractions;

/// <summary>
/// Tells the data layer which organization the current request belongs to.
/// The value must come from the authenticated token, never from client input.
/// </summary>
public interface ITenantContext
{
    /// <summary>Null for anonymous requests and for system administrators.</summary>
    Guid? OrganizationId { get; }

    bool IsSystemAdministrator { get; }
}
