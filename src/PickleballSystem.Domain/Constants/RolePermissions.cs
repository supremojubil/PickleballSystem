namespace PickleballSystem.Domain.Constants;

/// <summary>
/// Default permissions granted to each role. They are copied into the database
/// (as role claims) by the initializer, so they can later be adjusted per deployment.
/// The initializer only ADDS missing permissions, it never removes edited ones.
/// </summary>
public static class RolePermissions {
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> ByRole =
        new Dictionary<string, IReadOnlyList<string>> {
            [Roles.SystemAdministrator] = Permissions.All,

            [Roles.OrganizationOwner] = Permissions.All,

            [Roles.Manager] = new[]
            {
                Permissions.Organization.View,
                Permissions.Branch.View,
                Permissions.Branch.Edit,
                Permissions.Court.View,
                Permissions.Court.Create,
                Permissions.Court.Edit,
                Permissions.CourtRate.View,
                Permissions.CourtRate.Manage,
                Permissions.Booking.View,
                Permissions.Booking.Create,
                Permissions.Booking.Edit,
                Permissions.Booking.Cancel,
                Permissions.Customer.View,
                Permissions.Customer.Create,
                Permissions.Customer.Edit,
                Permissions.Payment.View,
                Permissions.Payment.Create,
                Permissions.Payment.Refund,
                Permissions.Report.View,
                Permissions.User.View
            },

            [Roles.Receptionist] = new[]
            {
                Permissions.Branch.View,
                Permissions.Court.View,
                Permissions.CourtRate.View,
                Permissions.Booking.View,
                Permissions.Booking.Create,
                Permissions.Booking.Edit,
                Permissions.Booking.Cancel,
                Permissions.Customer.View,
                Permissions.Customer.Create,
                Permissions.Customer.Edit,
                Permissions.Payment.View,
                Permissions.Payment.Create
            },

            [Roles.Cashier] = new[]
            {
                Permissions.Court.View,
                Permissions.Booking.View,
                Permissions.Customer.View,
                Permissions.Customer.Create,
                Permissions.Payment.View,
                Permissions.Payment.Create
            },

            [Roles.Coach] = new[]
            {
                Permissions.Court.View,
                Permissions.Booking.View,
                Permissions.Customer.View
            },

            // Customer self-service permissions arrive with the customer portal (Phase 3).
            [Roles.Customer] = Array.Empty<string>()
        };
}
