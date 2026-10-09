using Microsoft.AspNetCore.Mvc;
using PickleballSystem.Api.Authorization;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.CourtRates;
using PickleballSystem.Domain.Constants;

namespace PickleballSystem.Api.Controllers;

[Route("api/court-rates")]
public class CourtRatesController : ApiControllerBase {
    private readonly ICourtRateService _courtRateService;

    public CourtRatesController(ICourtRateService courtRateService) {
        _courtRateService = courtRateService;
    }

    [HttpGet]
    [HasPermission(Permissions.CourtRate.View)]
    public async Task<ActionResult<IReadOnlyList<CourtRateDto>>> GetRates([FromQuery] Guid? branchId, [FromQuery] Guid? courtId, [FromQuery] bool includeInactive, CancellationToken cancellationToken) {
        var rates = await _courtRateService.GetRatesAsync(branchId, courtId, includeInactive, cancellationToken);
        return Ok(rates);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.CourtRate.View)]
    public async Task<ActionResult<CourtRateDto>> GetRate(Guid id, CancellationToken cancellationToken) {
        var result = await _courtRateService.GetRateAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    [HasPermission(Permissions.CourtRate.Manage)]
    public async Task<ActionResult<CourtRateDto>> CreateRate(CreateCourtRateRequest request, CancellationToken cancellationToken) {
        var result = await _courtRateService.CreateRateAsync(request, cancellationToken);
        if (!result.Succeeded) {
            return ToErrorResponse(result);
        }
        return CreatedAtAction(nameof(GetRate), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.CourtRate.Manage)]
    public async Task<ActionResult<CourtRateDto>> UpdateRate(Guid id, UpdateCourtRateRequest request, CancellationToken cancellationToken) {
        var result = await _courtRateService.UpdateRateAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }
}
