using PickleballSystem.Domain.Common;
using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Domain.Entities;

/// <summary>
/// A player or client of the facility. The registration date is CreatedAtUtc.
/// Membership, booking history, payment history and total spending are added by the
/// modules that own that data (Booking, Payment, Membership).
/// </summary>
public class Customer : TenantEntity {
    /// <summary>Sequential number within the organization (1, 2, 3, ...).</summary>
    public int CustomerNumber { get; set; }

    /// <summary>Readable code derived from the number, for example C-000001.</summary>
    public string CustomerCode { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string ContactNumber { get; set; } = string.Empty;

    /// <summary>Optional. Stored in lower case and unique within the organization.</summary>
    public string? Email { get; set; }

    public string? Address { get; set; }

    public string? Notes { get; set; }

    public CustomerStatus Status { get; set; } = CustomerStatus.Active;
}
