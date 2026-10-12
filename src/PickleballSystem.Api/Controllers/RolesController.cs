using Microsoft.AspNetCore.Mvc;
using PickleballSystem.Api.Authorization;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Users;
using PickleballSystem.Domain.Constants;

namespace PickleballSystem.Api.Controllers;

[Route("api/roles")]
public class RolesController : ApiControllerBase {
    private readonly IUserService _userService;

    public RolesController(IUserService userService) {
        _userService = userService;
    }

    /// <summary>The roles that can be assigned to staff, with the permissions each one grants.</summary>
    [HttpGet]
    [HasPermission(Permissions.User.View)]
    public async Task<ActionResult<List<RoleDto>>> GetRoles(CancellationToken cancellationToken) {
        var roles = await _userService.GetRolesAsync(cancellationToken);
        return Ok(roles);
    }
}
