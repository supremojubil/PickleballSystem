namespace PickleballSystem.Application.Pricing;

/// <summary>A continuous period priced with one rate.</summary>
public class PriceSegment {
    public Guid RateId { get; set; }

    public string RateName { get; set; } = string.Empty;

    public decimal HourlyRate { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public int Minutes {
        get { return (int)(EndTime - StartTime).TotalMinutes; }
    }

    public decimal Amount {
        get { return Math.Round(HourlyRate * Minutes / 60m, 2, MidpointRounding.AwayFromZero); }
    }
}

/// <summary>A period for which no active rate applies, so it cannot be priced.</summary>
public class UncoveredPeriod {
    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }
}

public class PriceCalculation {
    public List<PriceSegment> Segments { get; } = new List<PriceSegment>();

    public List<UncoveredPeriod> UncoveredPeriods { get; } = new List<UncoveredPeriod>();

    public decimal TotalAmount {
        get { return Segments.Sum(segment => segment.Amount); }
    }
}
