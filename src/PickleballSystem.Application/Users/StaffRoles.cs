using PickleballSystem.Domain.Constants;

namespace PickleballSystem.Application.Users;

/// <summary>
/// The roles an organization owner may hand out. SystemAdministrator is a platform role and
/// Customer belongs to the customer portal, so neither can be assigned through the staff API.
/// </summary>
public static class StaffRoles {
    public static readonly IReadOnlyList<string> Assignable = new[]
    {
        Roles.OrganizationOwner,
        Roles.Manager,
        Roles.Receptionist,
        Roles.Cashier,
        Roles.Coach
    };

    /// <summary>Returns the canonical role name (case-insensitive match), or null if it is not assignable.</summary>
    public static string? Find(string? role) {
        if (string.IsNullOrWhiteSpace(role)) {
            return null;
        }

        return Assignable.FirstOrDefault(candidate => string.Equals(candidate, role.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
