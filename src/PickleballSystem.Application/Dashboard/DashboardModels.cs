using System.ComponentModel.DataAnnotations;
using PickleballSystem.Application.Payments;
using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Application.Dashboard;

public class DashboardRequest {
    /// <summary>Leave empty for all active branches of the organization.</summary>
    public Guid? BranchId { get; set; }

    [Range(1, 50)]
    public int UpcomingCount { get; set; } = 10;

    [Range(1, 50)]
    public int RecentTransactionCount { get; set; } = 10;
}

public class DashboardRevenueDto {
    public decimal GrossReceived { get; set; }

    public decimal Refunded { get; set; }

    public decimal NetRevenue { get; set; }

    public int PaymentCount { get; set; }
}

public class DashboardMethodRevenueDto {
    public PaymentMethod Method { get; set; }

    public decimal NetRevenue { get; set; }

    public int PaymentCount { get; set; }
}

public class DashboardBookingsDto {
    public int Total { get; set; }

    public int Pending { get; set; }

    public int Confirmed { get; set; }

    public int CheckedIn { get; set; }

    public int Completed { get; set; }

    public int Cancelled { get; set; }

    public int NoShow { get; set; }
}

public class DashboardCourtsDto {
    public int Total { get; set; }

    /// <summary>Open for play and free right now.</summary>
    public int Available { get; set; }

    /// <summary>Being played on right now (a booking covers this moment).</summary>
    public int Occupied { get; set; }

    public int Maintenance { get; set; }

    /// <summary>Courts whose status is Closed.</summary>
    public int Closed { get; set; }

    /// <summary>Courts that are fine, but the branch is outside its operating hours right now.</summary>
    public int OutsideOperatingHours { get; set; }
}

public class DashboardUtilizationDto {
    public decimal BookedHours { get; set; }

    public decimal AvailableHours { get; set; }

    public decimal UtilizationPercent { get; set; }
}

public class DashboardCustomersDto {
    public int Total { get; set; }

    public int Active { get; set; }

    public int NewThisMonth { get; set; }
}

public class DashboardUpcomingBookingDto {
    public Guid BookingId { get; set; }

    public string BookingCode { get; set; } = string.Empty;

    public string BranchName { get; set; } = string.Empty;

    public string CourtName { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    /// <summary>Branch-local times.</summary>
    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public BookingStatus Status { get; set; }

    public decimal TotalAmount { get; set; }

    public decimal BalanceDue { get; set; }

    public BookingPaymentStatus PaymentStatus { get; set; }
}

public class DashboardTransactionDto {
    /// <summary>"Payment" or "Refund".</summary>
    public string Type { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string BookingCode { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    /// <summary>Positive for a payment, negative for a refund.</summary>
    public decimal Amount { get; set; }

    public PaymentMethod Method { get; set; }

    public DateTime OccurredAtUtc { get; set; }
}

public class DashboardDto {
    public DateTime GeneratedAtUtc { get; set; }

    public string CurrencyCode { get; set; } = string.Empty;

    public Guid? BranchId { get; set; }

    /// <summary>Today means each branch's own local day.</summary>
    public DashboardRevenueDto RevenueToday { get; set; } = new DashboardRevenueDto();

    public List<DashboardMethodRevenueDto> RevenueTodayByMethod { get; set; } = new List<DashboardMethodRevenueDto>();

    public DashboardRevenueDto RevenueMonthToDate { get; set; } = new DashboardRevenueDto();

    /// <summary>Bookings that start today.</summary>
    public DashboardBookingsDto BookingsToday { get; set; } = new DashboardBookingsDto();

    public DashboardCourtsDto Courts { get; set; } = new DashboardCourtsDto();

    public DashboardUtilizationDto UtilizationToday { get; set; } = new DashboardUtilizationDto();

    public DashboardCustomersDto Customers { get; set; } = new DashboardCustomersDto();

    public List<DashboardUpcomingBookingDto> UpcomingBookings { get; set; } = new List<DashboardUpcomingBookingDto>();

    public List<DashboardTransactionDto> RecentTransactions { get; set; } = new List<DashboardTransactionDto>();
}
