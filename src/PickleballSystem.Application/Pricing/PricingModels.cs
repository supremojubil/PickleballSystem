using System.ComponentModel.DataAnnotations;
using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Application.Pricing;

public class PriceQuoteRequest {
    [Required]
    public Guid CourtId { get; set; }

    /// <summary>
    /// Local time at the branch, on a 30-minute mark, WITHOUT a time zone offset
    /// (for example 2026-10-12T15:00:00).
    /// </summary>
    [Required]
    public DateTime? StartTime { get; set; }

    [Required]
    public DateTime? EndTime { get; set; }

    /// <summary>
    /// Selects member or non-member rates. Once memberships exist, the booking flow
    /// will set this automatically from the customer.
    /// </summary>
    public bool IsMember { get; set; }
}

public class PriceQuoteLineDto {
    public Guid RateId { get; set; }

    public string RateName { get; set; } = string.Empty;

    public decimal HourlyRate { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public int Minutes { get; set; }

    public decimal Amount { get; set; }
}

public class PriceQuoteDto {
    public Guid CourtId { get; set; }

    public Guid BranchId { get; set; }

    public string CurrencyCode { get; set; } = string.Empty;

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public bool IsMember { get; set; }

    public List<PriceQuoteLineDto> Lines { get; set; } = new List<PriceQuoteLineDto>();

    public decimal TotalAmount { get; set; }
}
