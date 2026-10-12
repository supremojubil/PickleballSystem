using PickleballSystem.Domain.Common;

namespace PickleballSystem.Domain.Entities;

/// <summary>
/// One row per booking that has payments. Every payment, confirmation and refund bumps
/// Version, and Version is an EF concurrency token. If two staff members record a payment
/// for the same booking at the same moment, the second UPDATE finds a changed Version and
/// fails, so the balance can never be overpaid by a race. Kept separate from Booking so
/// payment activity never conflicts with booking status changes.
/// </summary>
public class BookingPaymentGuard : TenantEntity {
    public Guid BookingId { get; set; }

    public Guid Version { get; set; }
}
