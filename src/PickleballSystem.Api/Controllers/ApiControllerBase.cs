using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using PickleballSystem.Application.Common;

namespace PickleballSystem.Api.Controllers;

/// <summary>
/// Shared behavior for API controllers: maps a service Result to the right HTTP response.
/// </summary>
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult<T> ToActionResult<T>(Result<T> result)
    {
        switch (result.Status)
        {
            case ResultStatus.Ok:
                return Ok(result.Value);

            case ResultStatus.NotFound:
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Not found",
                    detail: result.Errors.FirstOrDefault());

            case ResultStatus.Conflict:
                return Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Conflict",
                    detail: result.Errors.FirstOrDefault());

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
