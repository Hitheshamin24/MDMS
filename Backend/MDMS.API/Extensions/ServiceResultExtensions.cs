using MDMS.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Extensions;

public static class ServiceResultExtensions
{
    public static IActionResult ToActionResult(this ControllerBase controller, ServiceResult result)
    {
        if (result.Succeeded)
            return controller.NoContent();

        return MapError(controller, result);
    }

    public static IActionResult ToActionResult<T>(this ControllerBase controller, ServiceResult<T> result)
    {
        if (result.Succeeded)
            return controller.Ok(result.Data);

        return MapError(controller, result);
    }

    private static IActionResult MapError(ControllerBase controller, ServiceResult result)
    {
        var payload = new { message = result.ErrorMessage ?? "Operation failed." };

        return result.ErrorType switch
        {
            ServiceErrorType.NotFound => controller.NotFound(payload),
            ServiceErrorType.Conflict => controller.Conflict(payload),
            ServiceErrorType.Forbidden => controller.StatusCode(StatusCodes.Status403Forbidden, payload),
            _ => controller.BadRequest(payload)
        };
    }
}
