using Microsoft.AspNetCore.Mvc;
using PickleballSystem.Api.Authorization;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Branches;
using PickleballSystem.Domain.Constants;

namespace PickleballSystem.Api.Controllers;

[Route("api/branches")]
public class BranchesController : ApiControllerBase
{
    private readonly IBranchService _branchService;

    public BranchesController(IBranchService branchService)
    {
        _branchService = branchService;
    }

    [HttpGet]
    [HasPermission(Permissions.Branch.View)]
    public async Task<ActionResult<IReadOnlyList<BranchDto>>> GetBranches(
        [FromQuery] bool includeInactive,
        CancellationToken cancellationToken)
    {
        var branches = await _branchService.GetBranchesAsync(includeInactive, cancellationToken);
        return Ok(branches);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Branch.View)]
    public async Task<ActionResult<BranchDto>> GetBranch(Guid id, CancellationToken cancellationToken)
    {
        var result = await _branchService.GetBranchAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    [HasPermission(Permissions.Branch.Create)]
    public async Task<ActionResult<BranchDto>> CreateBranch(
        CreateBranchRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _branchService.CreateBranchAsync(request, cancellationToken);

        if (!result.Succeeded)
        {
            return ToActionResult(result);
        }

        return CreatedAtAction(nameof(GetBranch), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.Branch.Edit)]
    public async Task<ActionResult<BranchDto>> UpdateBranch(
        Guid id,
        UpdateBranchRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _branchService.UpdateBranchAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet("{id:guid}/operating-hours")]
    [HasPermission(Permissions.Branch.View)]
    public async Task<ActionResult<List<OperatingHoursDto>>> GetOperatingHours(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _branchService.GetOperatingHoursAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPut("{id:guid}/operating-hours")]
    [HasPermission(Permissions.Branch.Edit)]
    public async Task<ActionResult<List<OperatingHoursDto>>> UpdateOperatingHours(
        Guid id,
        UpdateOperatingHoursRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _branchService.UpdateOperatingHoursAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }
}
