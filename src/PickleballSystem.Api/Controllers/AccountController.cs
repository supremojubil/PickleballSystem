using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Users;

namespace PickleballSystem.Api.Controllers;

[Route("api/account")]
[Authorize]
public class AccountController : ApiControllerBase {
    private readonly IUserService _userService;

    public AccountController(IUserService userService) {
        _userService = userService;
    }

    /// <summary>
    /// Changes the signed-in user's own password. The current token stops working afterwards,
    /// so sign in again with the new password.
    /// </summary>
    [HttpPost("change-password")]
    public async Task<ActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken) {
        var result = await _userService.ChangeOwnPasswordAsync(request, cancellationToken);

        if (!result.Succeeded) {
            return ToErrorResponse(result);
        }

        return NoContent();
    }
}
