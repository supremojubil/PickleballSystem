using System.ComponentModel.DataAnnotations;
using PickleballSystem.Application.Payments;
using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Application.Bookings;

public class CreateBookingRequest {
    [Required]
    public Guid CourtId { get; set; }

    [Required]
    public Guid CustomerId { get; set; }

    /// <summary>Branch-local time on a 30-minute mark, WITHOUT a time zone offset (2026-10-12T15:00:00).</summary>
    [Required]
    public DateTime? StartTime { get; set; }

    [Required]
    public DateTime? EndTime { get; set; }

    /// <summary>WalkIn or Staff. Online bookings come from the customer portal later.</summary>
    [EnumDataType(typeof(BookingSource))]
    public BookingSource Source { get; set; } = BookingSource.WalkIn;

    [StringLength(500)]
    public string? Notes { get; set; }
}

public class UpdateBookingRequest {
    [StringLength(500)]
    public string? Notes { get; set; }
}

public class RescheduleBookingRequest {
    /// <summary>Leave empty to stay on the same court. The court must be in the same branch.</summary>
    public Guid? CourtId { get; set; }

    [Required]
    public DateTime? StartTime { get; set; }

    [Required]
    public DateTime? EndTime { get; set; }
}

public class CancelBookingRequest {
    [StringLength(500)]
    public string? Reason { get; set; }
}

public class BookingSearchRequest {
    public Guid? BranchId { get; set; }

    public Guid? CourtId { get; set; }

    public Guid? CustomerId { get; set; }

    public BookingStatus? Status { get; set; }

    /// <summary>A local date at the branch. Requires BranchId.</summary>
    public DateOnly? Date { get; set; }

    [Range(1, 100000)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 25;
}

public class BookingSummaryDto {
    public Guid Id { get; set; }

    public string BookingCode { get; set; } = string.Empty;

    public Guid BranchId { get; set; }

    public string BranchName { get; set; } = string.Empty;

    public Guid CourtId { get; set; }

    public string CourtName { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }

    public string CustomerCode { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    /// <summary>Branch-local start time.</summary>
    public DateTime StartTime { get; set; }

    /// <summary>Branch-local end time.</summary>
    public DateTime EndTime { get; set; }

    public string TimeZoneId { get; set; } = string.Empty;

    public DateTime StartTimeUtc { get; set; }

    public DateTime EndTimeUtc { get; set; }

    public BookingStatus Status { get; set; }

    public BookingSource Source { get; set; }

    public string CurrencyCode { get; set; } = string.Empty;

    public decimal TotalAmount { get; set; }

    public bool IsMemberRate { get; set; }

    /// <summary>Money received minus money refunded.</summary>
    public decimal AmountPaid { get; set; }

    public decimal BalanceDue { get; set; }

    public BookingPaymentStatus PaymentStatus { get; set; }

    /// <summary>Money to hand back: everything for a cancelled booking, or an overpayment.</summary>
    public decimal RefundDueAmount { get; set; }
}

public class BookingPriceLineDto {
    public string RateName { get; set; } = string.Empty;

    public decimal HourlyRate { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public int Minutes { get; set; }

    public decimal Amount { get; set; }
}

public class BookingDto : BookingSummaryDto {
    public string? Notes { get; set; }

    public DateTime? CheckedInAtUtc { get; set; }

    public DateTime? CheckedOutAtUtc { get; set; }

    public DateTime? CancelledAtUtc { get; set; }

    public string? CancellationReason { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public List<BookingPriceLineDto> PriceLines { get; set; } = new List<BookingPriceLineDto>();
}
