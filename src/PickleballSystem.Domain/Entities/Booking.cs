using PickleballSystem.Domain.Common;
using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Domain.Entities;

/// <summary>
/// A court reservation. Times are stored in UTC together with the branch time zone that
/// was valid when the booking was made, so the local time can always be reconstructed.
/// The price is a snapshot: later changes to court rates never alter existing bookings.
/// </summary>
public class Booking : TenantEntity {
    /// <summary>Sequential number within the organization.</summary>
    public int BookingNumber { get; set; }

    /// <summary>Readable code derived from the number, for example B-000001.</summary>
    public string BookingCode { get; set; } = string.Empty;

    public Guid BranchId { get; set; }

    public Branch Branch { get; set; } = null!;

    public Guid CourtId { get; set; }

    public Court Court { get; set; } = null!;

    public Guid CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    public DateTime StartTimeUtc { get; set; }

    public DateTime EndTimeUtc { get; set; }

    public string TimeZoneId { get; set; } = string.Empty;

    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;

    public BookingSource Source { get; set; } = BookingSource.WalkIn;

    public string CurrencyCode { get; set; } = "PHP";

    public decimal TotalAmount { get; set; }

    public bool IsMemberRate { get; set; }

    public string? Notes { get; set; }

    public DateTime? CheckedInAtUtc { get; set; }

    public DateTime? CheckedOutAtUtc { get; set; }

    public DateTime? CancelledAtUtc { get; set; }

    public string? CancellationReason { get; set; }

    /// <summary>The user who created the booking (null for system-created bookings).</summary>
    public Guid? CreatedByUserId { get; set; }

    public ICollection<BookingPriceLine> PriceLines { get; set; } = new List<BookingPriceLine>();

    public ICollection<BookingSlot> Slots { get; set; } = new List<BookingSlot>();
}
