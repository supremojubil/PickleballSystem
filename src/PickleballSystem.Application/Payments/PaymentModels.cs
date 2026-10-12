using System.ComponentModel.DataAnnotations;
using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Application.Payments;

public class CreatePaymentRequest {
    [Required]
    public Guid BookingId { get; set; }

    [Required]
    [Range(0.01, 10000000.0)]
    public decimal? Amount { get; set; }

    [EnumDataType(typeof(PaymentMethod))]
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;

    /// <summary>Required for every method except cash (unless the payment is recorded as pending).</summary>
    [StringLength(100)]
    public string? ReferenceNumber { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    /// <summary>
    /// Use for payments that still have to be verified (for example a bank transfer).
    /// A pending payment does not count as money received until it is confirmed.
    /// </summary>
    public bool RecordAsPending { get; set; }

    /// <summary>Optional unique key (for example a GUID) so a retried request cannot charge twice.</summary>
    [StringLength(64)]
    public string? IdempotencyKey { get; set; }
}

public class ConfirmPaymentRequest {
    [StringLength(100)]
    public string? ReferenceNumber { get; set; }
}

public class RefundPaymentRequest {
    [Required]
    [Range(0.01, 10000000.0)]
    public decimal? Amount { get; set; }

    [Required]
    [StringLength(500, MinimumLength = 1)]
    public string Reason { get; set; } = string.Empty;

    /// <summary>How the money is returned. Defaults to the method of the original payment.</summary>
    public PaymentMethod? Method { get; set; }

    /// <summary>Required when the refund is not paid out in cash.</summary>
    [StringLength(100)]
    public string? ReferenceNumber { get; set; }
}

public class PaymentSearchRequest {
    public Guid? BookingId { get; set; }

    public Guid? CustomerId { get; set; }

    public Guid? BranchId { get; set; }

    public PaymentStatus? Status { get; set; }

    public PaymentMethod? Method { get; set; }

    [Range(1, 100000)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 25;
}

public class PaymentRefundDto {
    public Guid Id { get; set; }

    public decimal Amount { get; set; }

    public PaymentMethod Method { get; set; }

    public string? ReferenceNumber { get; set; }

    public string Reason { get; set; } = string.Empty;

    public DateTime RefundedAtUtc { get; set; }

    public Guid? RefundedByUserId { get; set; }
}

public class PaymentDto {
    public Guid Id { get; set; }

    public string PaymentCode { get; set; } = string.Empty;

    public Guid BookingId { get; set; }

    public string BookingCode { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }

    public string CustomerCode { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public Guid BranchId { get; set; }

    public decimal Amount { get; set; }

    public PaymentMethod Method { get; set; }

    public PaymentStatus Status { get; set; }

    public string? ReferenceNumber { get; set; }

    public string? ReceiptCode { get; set; }

    public DateTime? PaidAtUtc { get; set; }

    public string? Notes { get; set; }

    public decimal RefundedAmount { get; set; }

    /// <summary>How much of this payment can still be refunded.</summary>
    public decimal RefundableAmount { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public List<PaymentRefundDto> Refunds { get; set; } = new List<PaymentRefundDto>();
}
