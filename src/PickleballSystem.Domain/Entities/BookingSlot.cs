using PickleballSystem.Domain.Common;

namespace PickleballSystem.Domain.Entities;

/// <summary>
/// One 30-minute block of a court that is occupied by an active booking.
///
/// This table is what makes double booking impossible: it has a UNIQUE index on
/// (CourtId, SlotStartUtc), so the database itself rejects a second booking for a slot
/// that is already taken, no matter how many requests arrive at the same moment.
/// Slots are deleted when a booking is cancelled, marked no-show or rescheduled.
/// </summary>
public class BookingSlot : TenantEntity {
    public Guid BookingId { get; set; }

    public Booking Booking { get; set; } = null!;

    public Guid CourtId { get; set; }

    public Court Court { get; set; } = null!;

    public DateTime SlotStartUtc { get; set; }
}
