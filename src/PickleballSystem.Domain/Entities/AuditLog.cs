namespace PickleballSystem.Domain.Entities;

/// <summary>
/// One entry of the audit trail. The trail is append-only: the API offers no way to edit or
/// delete entries. It deliberately has no foreign keys, so entries survive whatever happens
/// to the records they describe. OrganizationId is null for events that belong to no
/// organization (for example a login attempt with an unknown email).
/// </summary>
public class AuditLog {
    public Guid Id { get; set; }

    public DateTime OccurredAtUtc { get; set; }

    public Guid? OrganizationId { get; set; }

    /// <summary>The person who did it (null for anonymous or system actions).</summary>
    public Guid? UserId { get; set; }

    /// <summary>Copied at the time of the action, so it stays correct if the user changes later.</summary>
    public string? UserEmail { get; set; }

    /// <summary>For example Booking.Created, Booking.Cancelled, Payment.Refunded, Auth.LoginFailed.</summary>
    public string Action { get; set; } = string.Empty;

    public string? EntityType { get; set; }

    public string? EntityId { get; set; }

    /// <summary>JSON: the values of a new record, or the old/new value of every changed field.</summary>
    public string? Details { get; set; }

    public string? IpAddress { get; set; }
}