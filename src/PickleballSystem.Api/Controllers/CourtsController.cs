using Microsoft.AspNetCore.Mvc;
using PickleballSystem.Api.Authorization;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Courts;
using PickleballSystem.Domain.Constants;
using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Api.Controllers;

[Route("api/courts")]
public class CourtsController : ApiControllerBase
{
    private readonly ICourtService _courtService;

    public CourtsController(ICourtService courtService)
    {
        _courtService = courtService;
    }

    [HttpGet]
    [HasPermission(Permissions.Court.View)]
    public async Task<ActionResult<IReadOnlyList<CourtDto>>> GetCourts(
        [FromQuery] Guid? branchId,
        [FromQuery] CourtStatus? status,
        CancellationToken cancellationToken)
    {
        var courts = await _courtService.GetCourtsAsync(branchId, status, cancellationToken);
        return Ok(courts);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Court.View)]
    public async Task<ActionResult<CourtDto>> GetCourt(Guid id, CancellationToken cancellationToken)
    {
        var result = await _courtService.GetCourtAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    [HasPermission(Permissions.Court.Create)]
    public async Task<ActionResult<CourtDto>> CreateCourt(
        CreateCourtRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _courtService.CreateCourtAsync(request, cancellationToken);

        if (!result.Succeeded)
        {
            return ToActionResult(result);
        }

        return CreatedAtAction(nameof(GetCourt), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.Court.Edit)]
    public async Task<ActionResult<CourtDto>> UpdateCourt(
        Guid id,
        UpdateCourtRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _courtService.UpdateCourtAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }
}
