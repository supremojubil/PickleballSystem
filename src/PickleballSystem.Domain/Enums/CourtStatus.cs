namespace PickleballSystem.Domain.Enums;

/// <summary>
/// Administrative status only. "Occupied" and "Reserved" are NOT stored here:
/// they are derived from bookings (Booking step), so they can never go stale.
/// A court that is retired is set to Closed (courts are never hard-deleted).
/// </summary>
public enum CourtStatus
{
    Available,
    Maintenance,
    Closed
}
