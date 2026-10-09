using Microsoft.AspNetCore.Mvc;
using PickleballSystem.Api.Authorization;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Holidays;
using PickleballSystem.Domain.Constants;

namespace PickleballSystem.Api.Controllers;

[Route("api/holidays")]
public class HolidaysController : ApiControllerBase {
    private readonly IHolidayService _holidayService;

    public HolidaysController(IHolidayService holidayService) {
        _holidayService = holidayService;
    }

    [HttpGet]
    [HasPermission(Permissions.CourtRate.View)]
    public async Task<ActionResult<List<HolidayDto>>> GetHolidays([FromQuery] Guid? branchId, [FromQuery] int? year, CancellationToken cancellationToken) {
        var result = await _holidayService.GetHolidaysAsync(branchId, year, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    [HasPermission(Permissions.CourtRate.Manage)]
    public async Task<ActionResult<HolidayDto>> CreateHoliday(CreateHolidayRequest request, CancellationToken cancellationToken) {
        var result = await _holidayService.CreateHolidayAsync(request, cancellationToken);
        if (!result.Succeeded) {
            return ToErrorResponse(result);
        }
        return Created($"/api/holidays/{result.Value!.Id}", result.Value);
    }

    [HttpDelete("{id:guid}")]
    [HasPermission(Permissions.CourtRate.Manage)]
    public async Task<ActionResult> DeleteHoliday(Guid id, CancellationToken cancellationToken) {
        var result = await _holidayService.DeleteHolidayAsync(id, cancellationToken);
        if (!result.Succeeded) {
            return ToErrorResponse(result);
        }
        return NoContent();
    }
}
