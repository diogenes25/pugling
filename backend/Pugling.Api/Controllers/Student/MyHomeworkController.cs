using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pugling.Api.Auth;
using Pugling.Api.Errors;

namespace Pugling.Api.Controllers.Student;

/// <summary>
/// The child's own homework (B-760): read it and hand in. Only the child's token has a homework list here; a supervisor reads
/// it under <c>supervisor/children/{childId}/homework</c>. A hand-in by the end of the due day averts the penalty, the
/// supervisor's acceptance brings the coins.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route(ApiRoutes.Student + "/homework")]
[Tags("Student – Homework")]
[Produces("application/json")]
[Authorize]
public class MyHomeworkController(HomeworkService homework, MediaImageProcessor images, MediaOptions mediaOptions) : ControllerBase
{
    /// <summary>The own homework with its hand-ins, latest due day first; <c>take</c> bounds the list (no default).</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<HomeworkResponse>>> List([FromQuery] int? take = null, CancellationToken ct = default)
    {
        if (!User.IsStudent() || User.ChildId() is not { } childId)
            return this.ProblemWithCode(ApiErrors.Forbidden, "Only the child reads its homework here.");
        if (take is < 1) return this.ProblemWithCode(ApiErrors.ValidationError, "take must be at least 1.");
        return Ok(await homework.ListAsync(childId, take, ct));
    }

    /// <summary>
    /// Hands the homework in with one to five photos of the exercise book (multipart, field <c>photos</c>, B-761): a hand-in
    /// counts only with a photo. Each file is decoded and re-encoded (metadata such as the location is dropped) and must stay
    /// under the media upload limit. Another hand-in after a rework note is the way back; after acceptance there is nothing to
    /// hand in. Homework from school (<c>fromSchool</c>) takes no photo - it is confirmed (<c>…/confirmation</c>). Somebody
    /// else's homework answers like an unknown one.
    /// </summary>
    [HttpPost("{homeworkId:int}/submissions")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<HomeworkResponse>> Submit(int homeworkId, [FromForm] HomeworkSubmissionForm form,
        CancellationToken ct)
    {
        if (!User.IsStudent() || User.ChildId() is not { } childId)
            return this.ProblemWithCode(ApiErrors.Forbidden, "Only the child hands in its homework.");
        var files = form.Photos ?? [];
        // An early way out before decoding up to 50 MB; the rule itself (also across calls) holds in SubmitAsync.
        if (files.Count > HomeworkService.MaxPhotosPerHandIn)
            return this.ProblemWithCode(ApiErrors.HomeworkPhotoLimit, $"At most {HomeworkService.MaxPhotosPerHandIn} photos per hand-in.");

        var photos = new List<RenderedVariant>(files.Count);
        foreach (var file in files)
        {
            if (file.Length == 0) return this.ProblemWithCode(ApiErrors.MediaNotAnImage, $"The file '{file.FileName}' is empty.");
            if (file.Length > mediaOptions.MaxUploadBytes)
                return this.ProblemWithCode(ApiErrors.MediaUploadTooLarge,
                    $"The file '{file.FileName}' exceeds the limit of {mediaOptions.MaxUploadBytes / (1024 * 1024)} MB.");
            using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer, ct);
            try
            {
                photos.Add(images.ProcessDocument(buffer.GetBuffer().AsSpan(0, (int)buffer.Length), HomeworkService.PhotoLongestEdge));
            }
            catch (ArgumentException e)
            {
                return this.ProblemWithCode(ApiErrors.MediaNotAnImage, $"'{file.FileName}': {e.Message}");
            }
        }
        var outcome = await homework.SubmitAsync(childId, homeworkId, photos, ct);
        return outcome.Error is { } error ? this.ProblemWithCode(error, outcome.Detail) : outcome.Value!;
    }

    /// <summary>
    /// "Ja, erledigt" for homework taken over from school (<c>fromSchool</c>, B-761 decision 9): no photo, and it is done at
    /// once (<c>Done</c>) - no review by the supervisor and no coins. In time it averts the penalty like any hand-in. Homework
    /// the supervisor set is handed in with a photo instead (<c>400</c>); a done one answers <c>409 homework_done</c>.
    /// </summary>
    [HttpPost("{homeworkId:int}/confirmation")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<HomeworkResponse>> Confirm(int homeworkId, CancellationToken ct)
    {
        if (!User.IsStudent() || User.ChildId() is not { } childId)
            return this.ProblemWithCode(ApiErrors.Forbidden, "Only the child confirms its homework.");
        var outcome = await homework.ConfirmAsync(childId, homeworkId, ct);
        return outcome.Error is { } error ? this.ProblemWithCode(error, outcome.Detail) : outcome.Value!;
    }

    /// <summary>
    /// One photo of the own homework as an image (B-761). Never public: the child fetches it with its token. A photo past its
    /// retention period answers <c>410 homework_photo_deleted</c>.
    /// </summary>
    [HttpGet("{homeworkId:int}/photos/{photoId:int}")]
    [Produces("image/webp", "application/problem+json")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK, "image/webp")]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status410Gone)]
    public async Task<IActionResult> Photo(int homeworkId, int photoId, CancellationToken ct)
    {
        if (!User.IsStudent() || User.ChildId() is not { } childId)
            return this.ProblemWithCode(ApiErrors.Forbidden, "Only the child reads its homework here.");
        return this.HomeworkPhoto(await homework.ReadPhotoAsync(childId, homeworkId, photoId, ct));
    }

    /// <summary>Five photos at the media limit, plus room for the multipart framing.</summary>
    private const long MaxRequestBytes = HomeworkService.MaxPhotosPerHandIn * 10L * 1024 * 1024 + 1024 * 1024;
}
