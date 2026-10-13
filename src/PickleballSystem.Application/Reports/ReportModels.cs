using System.ComponentModel.DataAnnotations;
using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Application.Reports;

public enum ReportGrouping {
    Day,
    Week,
    Month,
    Year
}

// ---------------------------------------------------------------- sales

public class SalesReportRequest {
    /// <summary>First local day of the report (branch time).</summary>
    [Required]
    public DateOnly? From { get; set; }

    /// <summary>Last local day of the report (inclusive). At most 366 days after From.</summary>
    [Required]
    public DateOnly? To { get; set; }

    [EnumDataType(typeof(ReportGrouping))]
    public ReportGrouping GroupBy { get; set; } = ReportGrouping.Day;

    public Guid? BranchId { get; set; }

    /// <summary>Only payments of bookings on this court.</summary>
    public Guid? CourtId { get; set; }

    public Guid? CustomerId { get; set; }

    /// <summary>Money received with this method, and money refunded with this method.</summary>
    public PaymentMethod? Method { get; set; }
}

public class SalesTotalsDto {
    /// <summary>Money received (payments that are Paid or later Refunded).</summary>
    public decimal GrossReceived { get; set; }

    /// <summary>Money returned to customers in the period.</summary>
    public decimal Refunded { get; set; }

    /// <summary>GrossReceived minus Refunded.</summary>
    public decimal NetRevenue { get; set; }

    public int PaymentCount { get; set; }

    public int RefundCount { get; set; }
}

public class SalesPeriodDto : SalesTotalsDto {
    /// <summary>First day of the day/week (Monday)/month/year.</summary>
    public DateOnly PeriodStart { get; set; }

    public string Label { get; set; } = string.Empty;
}

public class SalesMethodDto : SalesTotalsDto {
    public PaymentMethod Method { get; set; }
}

public class SalesReportDto {
    public DateOnly From { get; set; }

    public DateOnly To { get; set; }

    public ReportGrouping GroupBy { get; set; }

    public string CurrencyCode { get; set; } = string.Empty;

    public SalesTotalsDto Totals { get; set; } = new SalesTotalsDto();

    public List<SalesPeriodDto> Periods { get; set; } = new List<SalesPeriodDto>();

    public List<SalesMethodDto> ByMethod { get; set; } = new List<SalesMethodDto>();
}

// ---------------------------------------------------------------- bookings

public class BookingReportRequest {
    [Required]
    public DateOnly? From { get; set; }

    [Required]
    public DateOnly? To { get; set; }

    public Guid? BranchId { get; set; }

    public Guid? CourtId { get; set; }

    public Guid? CustomerId { get; set; }
}

public class BookingStatusCountDto {
    public BookingStatus Status { get; set; }

    public int Count { get; set; }
}

public class BookingDayDto {
    public DateOnly Date { get; set; }

    public int Total { get; set; }

    public int Cancelled { get; set; }

    public int NoShow { get; set; }

    public decimal BookedHours { get; set; }
}

public class PeakHourDto {
    /// <summary>Local hour of the day, 0 to 23.</summary>
    public int Hour { get; set; }

    /// <summary>Hours of court time that were booked during this hour of the day.</summary>
    public decimal BookedHours { get; set; }

    /// <summary>Bookings that start during this hour.</summary>
    public int BookingsStarting { get; set; }
}

public class CourtUtilizationDto {
    public Guid CourtId { get; set; }

    public string CourtName { get; set; } = string.Empty;

    public string BranchName { get; set; } = string.Empty;

    public int BookingCount { get; set; }

    public decimal BookedHours { get; set; }

    /// <summary>Operating hours of the branch in the period.</summary>
    public decimal AvailableHours { get; set; }

    public decimal UtilizationPercent { get; set; }
}

public class BookingReportDto {
    public DateOnly From { get; set; }

    public DateOnly To { get; set; }

    public int TotalBookings { get; set; }

    /// <summary>Booked court time of bookings that held the court (not cancelled, not no-show).</summary>
    public decimal TotalBookedHours { get; set; }

    /// <summary>Cancelled bookings as a percentage of all bookings in the period.</summary>
    public decimal CancellationRatePercent { get; set; }

    /// <summary>No-show bookings as a percentage of all bookings in the period.</summary>
    public decimal NoShowRatePercent { get; set; }

    public List<BookingStatusCountDto> ByStatus { get; set; } = new List<BookingStatusCountDto>();

    public List<BookingDayDto> ByDay { get; set; } = new List<BookingDayDto>();

    public List<PeakHourDto> PeakHours { get; set; } = new List<PeakHourDto>();

    public List<CourtUtilizationDto> CourtUtilization { get; set; } = new List<CourtUtilizationDto>();
}

// ---------------------------------------------------------------- customers

public class TopCustomersRequest {
    [Required]
    public DateOnly? From { get; set; }

    [Required]
    public DateOnly? To { get; set; }

    public Guid? BranchId { get; set; }

    [Range(1, 100)]
    public int Top { get; set; } = 10;
}

public class TopCustomerDto {
    public Guid CustomerId { get; set; }

    public string CustomerCode { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    /// <summary>Bookings in the period that held the court.</summary>
    public int BookingCount { get; set; }

    /// <summary>Money received from the customer minus money refunded to them in the period.</summary>
    public decimal NetSpending { get; set; }
}

public class TopCustomersReportDto {
    public DateOnly From { get; set; }

    public DateOnly To { get; set; }

    public string CurrencyCode { get; set; } = string.Empty;

    public List<TopCustomerDto> Customers { get; set; } = new List<TopCustomerDto>();
}
