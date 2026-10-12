namespace PickleballSystem.Domain.Enums;

/// <summary>
/// Pending   -> Paid, Failed, Cancelled
/// Paid      -> Refunded (only when the full amount has been refunded)
/// Failed, Cancelled and Refunded are final.
/// Only Paid and Refunded payments count as money received.
/// </summary>
public enum PaymentStatus {
    Pending,
    Paid,
    Failed,
    Cancelled,
    Refunded
}
