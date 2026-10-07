using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Auth;
using PickleballSystem.Application.Common;
using PickleballSystem.Domain.Constants;

namespace PickleballSystem.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ICurrentUser _currentUser;
    private readonly ITenantContext _tenantContext;

    public AuthController(
        IAuthService authService,
        ICurrentUser currentUser,
        ITenantContext tenantContext)
    {
        _authService = authService;
        _currentUser = currentUser;
        _tenantContext = tenantContext;
    }

    /// <summary>Creates a new pickleball business with its owner account and a default branch.</summary>
    [HttpPost("register-organization")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> RegisterOrganization(
        RegisterOrganizationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.RegisterOrganizationAsync(request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.LoginAsync(request, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Returns the identity, roles and permissions contained in the current token.</summary>
    [HttpGet("me")]
    [Authorize]
    public ActionResult<CurrentUserDto> Me()
    {
        var dto = new CurrentUserDto
        {
            UserId = _currentUser.UserId ?? Guid.Empty,
            Email = _currentUser.Email ?? string.Empty,
            FullName = User.FindFirst(AppClaimTypes.FullName)?.Value ?? string.Empty,
            OrganizationId = _tenantContext.OrganizationId,
            Roles = User.FindAll(AppClaimTypes.Role).Select(claim => claim.Value).ToList(),
            Permissions = User.FindAll(AppClaimTypes.Permission).Select(claim => claim.Value).ToList()
        };

        return Ok(dto);
    }

    private ActionResult<AuthResponse> ToActionResult(Result<AuthResponse> result)
    {
        switch (result.Status)
        {
            case ResultStatus.Ok:
                return Ok(result.Value);

            case ResultStatus.Unauthorized:
                return Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Authentication failed",
                    detail: result.Errors.FirstOrDefault());

            default:
                var modelState = new ModelStateDictionary();
                foreach (var error in result.Errors)
                {
                    modelState.AddModelError(string.Empty, error);
                }

                return ValidationProblem(modelState);
        }
    }
}
