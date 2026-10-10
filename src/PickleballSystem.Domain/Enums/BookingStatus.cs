namespace PickleballSystem.Domain.Enums;

/// <summary>
/// Allowed transitions:
///   Pending   -> Confirmed, Cancelled
///   Confirmed -> CheckedIn, Cancelled, NoShow
///   CheckedIn -> Completed
/// Completed, Cancelled and NoShow are final. Cancelled and NoShow release the court.
/// </summary>
public enum BookingStatus {
    Pending,
    Confirmed,
    CheckedIn,
    Completed,
    Cancelled,
    NoShow
}
