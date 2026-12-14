namespace Pugling.Api.Controllers.Supervisor;

/// <summary>
/// Form of a class-test scan upload (multipart/form-data, B-3202): the photographed pages of the corrected test. Not in the
/// contracts project for the same reason as <c>HomeworkSubmissionForm</c> - <see cref="IFormFile"/> is an ASP.NET Core type.
/// </summary>
/// <param name="Pages">One to five image files under the field name <c>pages</c>; the server re-encodes each one.</param>
public record ClassTestScanForm(IReadOnlyList<IFormFile>? Pages);
