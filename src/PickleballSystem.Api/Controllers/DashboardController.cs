using Microsoft.AspNetCore.Mvc;
using PickleballSystem.Api.Authorization;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Dashboard;
using PickleballSystem.Domain.Constants;

namespace PickleballSystem.Api.Controllers;

[Route("api/dashboard")]
public class DashboardController : ApiControllerBase {
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService) {
        _dashboardService = dashboardService;
    }

    /// <summary>Live figures for the front page. "Today" is each branch's own local day.</summary>
    [HttpGet]
    [HasPermission(Permissions.Report.View)]
    public async Task<ActionResult<DashboardDto>> GetDashboard([FromQuery] DashboardRequest request, CancellationToken cancellationToken) {
        var result = await _dashboardService.GetDashboardAsync(request, cancellationToken);
        return ToActionResult(result);
    }
}
