using PickleballSystem.Domain.Common;
using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Domain.Entities;

/// <summary>
/// Money received for a booking. A payment is never edited or deleted after it is Paid:
/// returning money is recorded as a PaymentRefund, so the original transaction stays traceable.
/// Phase 2 (POS) will add a nullable SaleId in the same way BookingId works here.
/// </summary>
public class Payment : TenantEntity {
    /// <summary>Sequential number within the organization.</summary>
    public int PaymentNumber { get; set; }

    /// <summary>Readable code derived from the number, for example P-000001.</summary>
    public string PaymentCode { get; set; } = string.Empty;

    public Guid BookingId { get; set; }

    public Booking Booking { get; set; } = null!;

    /// <summary>Copied from the booking so payment history by branch/customer needs no joins.</summary>
    public Guid BranchId { get; set; }

    public Guid CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    public decimal Amount { get; set; }

    public PaymentMethod Method { get; set; }

    public PaymentStatus Status { get; set; }

    /// <summary>GCash/Maya/bank/card reference. Required for every method except cash.</summary>
    public string? ReferenceNumber { get; set; }

    /// <summary>Sequential receipt number, assigned when the payment becomes Paid.</summary>
    public int? ReceiptNumber { get; set; }

    /// <summary>Readable receipt code, for example R-000001.</summary>
    public string? ReceiptCode { get; set; }

    public DateTime? PaidAtUtc { get; set; }

    public string? Notes { get; set; }

    /// <summary>
    /// Optional client-generated key. Sending the same key twice returns the first payment
    /// instead of charging twice (protects against double clicks and retries).
    /// </summary>
    public string? IdempotencyKey { get; set; }

    public Guid? RecordedByUserId { get; set; }

    public ICollection<PaymentRefund> Refunds { get; set; } = new List<PaymentRefund>();
}
