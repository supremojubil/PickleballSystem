using Microsoft.AspNetCore.Mvc;
using PickleballSystem.Api.Authorization;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Common;
using PickleballSystem.Application.Users;
using PickleballSystem.Domain.Constants;

namespace PickleballSystem.Api.Controllers;

/// <summary>Staff of the caller's own organization.</summary>
[Route("api/users")]
public class UsersController : ApiControllerBase {
    private readonly IUserService _userService;

    public UsersController(IUserService userService) {
        _userService = userService;
    }

    [HttpGet]
    [HasPermission(Permissions.User.View)]
    public async Task<ActionResult<PagedResult<StaffUserDto>>> SearchStaff([FromQuery] StaffSearchRequest request, CancellationToken cancellationToken) {
        var result = await _userService.SearchAsync(request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.User.View)]
    public async Task<ActionResult<StaffUserDto>> GetStaff(Guid id, CancellationToken cancellationToken) {
        var result = await _userService.GetAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    [HasPermission(Permissions.User.Manage)]
    public async Task<ActionResult<StaffUserDto>> CreateStaff(CreateStaffRequest request, CancellationToken cancellationToken) {
        var result = await _userService.CreateAsync(request, cancellationToken);

        if (!result.Succeeded) {
            return ToErrorResponse(result);
        }

        return CreatedAtAction(nameof(GetStaff), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.User.Manage)]
    public async Task<ActionResult<StaffUserDto>> UpdateStaff(Guid id, UpdateStaffRequest request, CancellationToken cancellationToken) {
        var result = await _userService.UpdateAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Replaces the staff member's role. Their old tokens stop working immediately.</summary>
    [HttpPut("{id:guid}/role")]
    [HasPermission(Permissions.User.Manage)]
    public async Task<ActionResult<StaffUserDto>> SetRole(Guid id, SetStaffRoleRequest request, CancellationToken cancellationToken) {
        var result = await _userService.SetRoleAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Replaces the list of branches the staff member works at.</summary>
    [HttpPut("{id:guid}/branches")]
    [HasPermission(Permissions.User.Manage)]
    public async Task<ActionResult<StaffUserDto>> SetBranches(Guid id, SetStaffBranchesRequest request, CancellationToken cancellationToken) {
        var result = await _userService.SetBranchesAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("{id:guid}/reset-password")]
    [HasPermission(Permissions.User.Manage)]
    public async Task<ActionResult> ResetPassword(Guid id, ResetStaffPasswordRequest request, CancellationToken cancellationToken) {
        var result = await _userService.ResetPasswordAsync(id, request, cancellationToken);

        if (!result.Succeeded) {
            return ToErrorResponse(result);
        }

        return NoContent();
    }

    [HttpPost("{id:guid}/unlock")]
    [HasPermission(Permissions.User.Manage)]
    public async Task<ActionResult<StaffUserDto>> Unlock(Guid id, CancellationToken cancellationToken) {
        var result = await _userService.UnlockAsync(id, cancellationToken);
        return ToActionResult(result);
    }
}
