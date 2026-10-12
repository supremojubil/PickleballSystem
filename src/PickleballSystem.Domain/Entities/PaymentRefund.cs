using PickleballSystem.Domain.Common;
using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Domain.Entities;

/// <summary>Money returned to a customer. The refund date is CreatedAtUtc.</summary>
public class PaymentRefund : TenantEntity {
    public Guid PaymentId { get; set; }

    public Payment Payment { get; set; } = null!;

    /// <summary>Copied from the payment so booking totals need no join.</summary>
    public Guid BookingId { get; set; }

    public decimal Amount { get; set; }

    public PaymentMethod Method { get; set; }

    public string? ReferenceNumber { get; set; }

    public string Reason { get; set; } = string.Empty;

    public Guid? RefundedByUserId { get; set; }
}
