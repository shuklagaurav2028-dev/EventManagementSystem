using Microsoft.AspNetCore.Mvc;

namespace EventManagement.API.Common;

public static class ControllerExtensions
{
    /// <summary>Maps a ServiceResult to the matching HTTP response.</summary>
    public static IActionResult ToActionResult<T>(this ControllerBase c, ServiceResult<T> r) =>
        r.Status switch
        {
            ResultStatus.Ok => c.Ok(r.Value),
            ResultStatus.Created => c.StatusCode(StatusCodes.Status201Created, r.Value),
            ResultStatus.BadRequest => c.BadRequest(new { message = r.Error }),
            ResultStatus.NotFound => c.NotFound(new { message = r.Error }),
            ResultStatus.Forbidden => c.StatusCode(StatusCodes.Status403Forbidden, new { message = r.Error }),
            ResultStatus.Conflict => c.Conflict(new { message = r.Error }),
            _ => c.StatusCode(StatusCodes.Status500InternalServerError)
        };
}
