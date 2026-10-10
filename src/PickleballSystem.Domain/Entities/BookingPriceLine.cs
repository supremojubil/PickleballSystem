using PickleballSystem.Domain.Common;

namespace PickleballSystem.Domain.Entities;

/// <summary>One line of the price breakdown, copied from the rates at booking time.</summary>
public class BookingPriceLine : TenantEntity {
    public Guid BookingId { get; set; }

    public Booking Booking { get; set; } = null!;

    /// <summary>Id of the rate that was used. Not a foreign key, so rate history can change freely.</summary>
    public Guid RateId { get; set; }

    public string RateName { get; set; } = string.Empty;

    public decimal HourlyRate { get; set; }

    public DateTime StartTimeUtc { get; set; }

    public DateTime EndTimeUtc { get; set; }

    public int Minutes { get; set; }

    public decimal Amount { get; set; }
}
