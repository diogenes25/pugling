using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Errors;

namespace Pugling.Api.Controllers;

/// <summary>How a homework photo goes out (B-761) - the same for the child and the supervisor.</summary>
public static class HomeworkPhotoResult
{
    /// <summary>
    /// The image, or the problem. <c>no-store</c> keeps a child's exercise book out of every cache between server and browser:
    /// the photo is read with a token, and a cached copy would outlive both the token and the retention period.
    /// </summary>
    public static IActionResult HomeworkPhoto(this ControllerBase controller, HomeworkService.PhotoRead read)
    {
        if (read.Error is { } error) return controller.ProblemWithCode(error, read.Detail);
        controller.Response.Headers.CacheControl = "no-store";
        return controller.File(read.Content!, "image/webp");
    }
}
