using Microsoft.AspNetCore.Mvc;
using PickleballSystem.Api.Authorization;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Availability;
using PickleballSystem.Domain.Constants;

namespace PickleballSystem.Api.Controllers;

[Route("api/availability")]
public class AvailabilityController : ApiControllerBase {
    private readonly IAvailabilityService _availabilityService;

    public AvailabilityController(IAvailabilityService availabilityService) {
        _availabilityService = availabilityService;
    }

    /// <summary>The 30-minute slot calendar (Available / Booked / Unavailable) of every court of a branch.</summary>
    [HttpGet]
    [HasPermission(Permissions.Booking.View)]
    public async Task<ActionResult<AvailabilityDto>> GetAvailability([FromQuery] Guid branchId, [FromQuery] DateOnly date, CancellationToken cancellationToken) {
        var result = await _availabilityService.GetAvailabilityAsync(branchId, date, cancellationToken);
        return ToActionResult(result);
    }
}
