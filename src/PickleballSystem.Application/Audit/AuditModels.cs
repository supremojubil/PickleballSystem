using System.ComponentModel.DataAnnotations;

namespace PickleballSystem.Application.Audit;

/// <summary>An event written explicitly by a service (things that are not a database change, like a login).</summary>
public class AuditEvent {
    public string Action { get; set; } = string.Empty;

    public string? EntityType { get; set; }

    public string? EntityId { get; set; }

    /// <summary>Anything that can be serialized to JSON. Never put passwords or tokens in here.</summary>
    public object? Details { get; set; }

    /// <summary>Defaults to the organization of the current user.</summary>
    public Guid? OrganizationId { get; set; }

    /// <summary>Defaults to the current user.</summary>
    public Guid? UserId { get; set; }

    public string? UserEmail { get; set; }
}

public class AuditLogSearchRequest {
    /// <summary>Start of the period, in UTC (for example 2026-10-12T00:00:00Z).</summary>
    public DateTime? FromUtc { get; set; }

    public DateTime? ToUtc { get; set; }

    public Guid? UserId { get; set; }

    /// <summary>Matches actions that start with this text, for example "Booking" or "Payment.Refund".</summary>
    [StringLength(100)]
    public string? Action { get; set; }

    [StringLength(100)]
    public string? EntityType { get; set; }

    [StringLength(100)]
    public string? EntityId { get; set; }

    /// <summary>Only used by system administrators.</summary>
    public Guid? OrganizationId { get; set; }

    [Range(1, 100000)]
    public int Page { get; set; } = 1;

    [Range(1, 200)]
    public int PageSize { get; set; } = 50;
}

public class AuditLogDto {
    public Guid Id { get; set; }

    public DateTime OccurredAtUtc { get; set; }

    public Guid? UserId { get; set; }

    public string? UserEmail { get; set; }

    public string Action { get; set; } = string.Empty;

    public string? EntityType { get; set; }

    public string? EntityId { get; set; }

    /// <summary>JSON text describing what happened.</summary>
    public string? Details { get; set; }

    public string? IpAddress { get; set; }
}
