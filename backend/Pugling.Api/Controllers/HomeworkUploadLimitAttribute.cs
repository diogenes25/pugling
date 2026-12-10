using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Pugling.Api.Controllers;

/// <summary>
/// Request limit of a homework hand-in taken from <c>Media:MaxUploadBytes</c> (B-1321): five photos at the configured limit
/// plus room for the framing. A fixed bound in an attribute would make Kestrel refuse five large photos once the configured
/// limit is raised, instead of the per-file <c>media_upload_too_large</c>. The multipart limit applies per section (per file),
/// so it is set to the same bound only to stay out of the way of the per-file check.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class HomeworkUploadLimitAttribute : Attribute, IFilterFactory
{
    /// <summary>Room for the multipart framing around the files.</summary>
    public const long FramingBytes = 1024 * 1024;

    /// <inheritdoc />
    public bool IsReusable => true;

    /// <inheritdoc />
    public IFilterMetadata CreateInstance(IServiceProvider serviceProvider) =>
        new Limit(HomeworkService.MaxPhotosPerHandIn * serviceProvider.GetRequiredService<MediaOptions>().MaxUploadBytes + FramingBytes);

    // A resource filter runs before model binding reads the form; nothing in this app reads it earlier.
    internal sealed class Limit(long bytes) : IResourceFilter
    {
        public void OnResourceExecuting(ResourceExecutingContext context)
        {
            var features = context.HttpContext.Features;
            if (features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } size) size.MaxRequestBodySize = bytes;
            // Only while the form is unread, as RequestFormLimitsFilter does: a read form keeps the limits it was read with.
            if (features.Get<IFormFeature>()?.Form is null)
                features.Set<IFormFeature>(new FormFeature(context.HttpContext.Request, new FormOptions { MultipartBodyLengthLimit = bytes }));
        }

        public void OnResourceExecuted(ResourceExecutedContext context) { }
    }
}
