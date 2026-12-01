namespace Pugling.Api.Controllers.Student;

/// <summary>
/// Form of a homework hand-in (multipart/form-data, B-761): the photos of the exercise book. Not in the contracts project for
/// the same reason as <c>MediaUploadForm</c> - <see cref="IFormFile"/> is an ASP.NET Core type.
/// </summary>
/// <param name="Photos">One to five image files under the field name <c>photos</c>; the server re-encodes each one.</param>
public record HomeworkSubmissionForm(IReadOnlyList<IFormFile>? Photos);
