namespace PickleballSystem.Domain.Constants;

/// <summary>
/// Permission names in the form Module.Action. New modules add their own nested class
/// and extend the All list.
/// </summary>
public static class Permissions {
    public static class Organization {
        public const string View = "Organization.View";
        public const string Edit = "Organization.Edit";
    }

    public static class Branch {
        public const string View = "Branch.View";
        public const string Create = "Branch.Create";
        public const string Edit = "Branch.Edit";
    }

    public static class Court {
        public const string View = "Court.View";
        public const string Create = "Court.Create";
        public const string Edit = "Court.Edit";
    }

    public static class CourtRate {
        public const string View = "CourtRate.View";
        public const string Manage = "CourtRate.Manage";
    }

    public static class Booking {
        public const string View = "Booking.View";
        public const string Create = "Booking.Create";
        public const string Edit = "Booking.Edit";
        public const string Cancel = "Booking.Cancel";
    }

    public static class Customer {
        public const string View = "Customer.View";
        public const string Create = "Customer.Create";
        public const string Edit = "Customer.Edit";
    }

    public static class Payment {
        public const string View = "Payment.View";
        public const string Create = "Payment.Create";
        public const string Refund = "Payment.Refund";
    }

    public static class Report {
        public const string View = "Report.View";
    }

    public static class User {
        public const string View = "User.View";
        public const string Manage = "User.Manage";
    }

    public static class AuditLog {
        public const string View = "AuditLog.View";
    }

    public static readonly IReadOnlyList<string> All = new[]
    {
        Organization.View,
        Organization.Edit,
        Branch.View,
        Branch.Create,
        Branch.Edit,
        Court.View,
        Court.Create,
        Court.Edit,
        CourtRate.View,
        CourtRate.Manage,
        Booking.View,
        Booking.Create,
        Booking.Edit,
        Booking.Cancel,
        Customer.View,
        Customer.Create,
        Customer.Edit,
        Payment.View,
        Payment.Create,
        Payment.Refund,
        Report.View,
        User.View,
        User.Manage,
        AuditLog.View
    };
}
