namespace PickleballSystem.Domain.Enums;

/// <summary>Customers are deactivated, never deleted, so bookings and payments stay traceable.</summary>
public enum CustomerStatus {
    Active,
    Inactive
}
