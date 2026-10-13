using Microsoft.AspNetCore.Mvc;
using PickleballSystem.Api.Authorization;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Reports;
using PickleballSystem.Domain.Constants;

namespace PickleballSystem.Api.Controllers;

/// <summary>
/// Read-only reports. Dates are local days at the branch. Revenue is net: money received
/// minus money refunded.
/// </summary>
[Route("api/reports")]
public class ReportsController : ApiControllerBase {
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService) {
        _reportService = reportService;
    }

    /// <summary>Daily, weekly, monthly or annual sales, with a breakdown by payment method.</summary>
    [HttpGet("sales")]
    [HasPermission(Permissions.Report.View)]
    public async Task<ActionResult<SalesReportDto>> GetSalesReport([FromQuery] SalesReportRequest request, CancellationToken cancellationToken) {
        var result = await _reportService.GetSalesReportAsync(request, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Booking counts, cancellation and no-show rates, peak hours and court utilization.</summary>
    [HttpGet("bookings")]
    [HasPermission(Permissions.Report.View)]
    public async Task<ActionResult<BookingReportDto>> GetBookingReport([FromQuery] BookingReportRequest request, CancellationToken cancellationToken) {
        var result = await _reportService.GetBookingReportAsync(request, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>The customers who spent the most in the period.</summary>
    [HttpGet("customers/top")]
    [HasPermission(Permissions.Report.View)]
    public async Task<ActionResult<TopCustomersReportDto>> GetTopCustomers([FromQuery] TopCustomersRequest request, CancellationToken cancellationToken) {
        var result = await _reportService.GetTopCustomersAsync(request, cancellationToken);
        return ToActionResult(result);
    }
}
