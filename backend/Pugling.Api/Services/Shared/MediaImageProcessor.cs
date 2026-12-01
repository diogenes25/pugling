using SkiaSharp;

namespace Pugling.Api.Services.Shared;

/// <summary>A generated resolution: the finished bytes plus the dimensions that belong to the variant.</summary>
public record RenderedVariant(MediaPurpose Purpose, int Width, int Height, string Format, byte[] Content);

/// <summary>Result of processing an upload.</summary>
/// <param name="Variants">The generated resolutions (at least one).</param>
/// <param name="Placeholder">Dominant color as hex – the client can color the area before the image arrives.</param>
public record ProcessedImage(IReadOnlyList<RenderedVariant> Variants, string Placeholder);

/// <summary>
/// Generates the resolutions of the media store from an uploaded image file.
/// <para>
/// Three decisions are baked in here that can't be changed cheaply later:
/// <list type="bullet">
/// <item><b>No upscaling.</b> If the source is smaller than a target size, it is not blown up –
/// that would only produce blurry, larger files. The variant is then created at source size.</item>
/// <item><b>No cropping.</b> Scaling always preserves the aspect ratio into a box. Cropping to a
/// fixed format could cut off the head on a motif like "running unicorn" – only a human can make
/// such a call. That's why the upload also does <b>not</b> generate a
/// <see cref="MediaPurpose.Hero"/>: the wide hero format requires editorial cropping.</item>
/// <item><b>WebP.</b> One format for all slots – noticeably smaller than PNG/JPEG at the same
/// quality and universally supported. Anyone wanting AVIF alongside it can add the variant via the API.</item>
/// </list>
/// </para>
/// </summary>
public class MediaImageProcessor
{
    /// <summary>Target sizes per purpose (longest edge in pixels).</summary>
    private static readonly (MediaPurpose Purpose, int LongestEdge)[] Targets =
    [
        (MediaPurpose.Thumb, 128),
        (MediaPurpose.Card, 512),
        (MediaPurpose.Full, 1024),
    ];

    private const int WebpQuality = 82;
    private const string Format = "webp";

    /// <summary>
    /// Decodes the upload and renders the resolutions. Throws <see cref="ArgumentException"/> if the
    /// file is not a decodable image – the controller turns that into a clean 400.
    /// </summary>
    public ProcessedImage Process(ReadOnlySpan<byte> source)
    {
        using var original = SKBitmap.Decode(source)
            ?? throw new ArgumentException("The file could not be decoded as an image.");

        var longest = Math.Max(original.Width, original.Height);
        var variants = new List<RenderedVariant>();
        var emittedSizes = new HashSet<(int, int)>();

        foreach (var (purpose, edge) in Targets)
        {
            // Never upscale: the source is the upper bound.
            var scale = Math.Min(1.0, (double)edge / longest);
            var width = Math.Max(1, (int)Math.Round(original.Width * scale));
            var height = Math.Max(1, (int)Math.Round(original.Height * scale));

            // If the same size came out twice (a small source), one file is enough - the selection falls back
            // to the next best purpose anyway when the requested one is missing.
            if (!emittedSizes.Add((width, height))) continue;

            variants.Add(new RenderedVariant(purpose, width, height, Format, Encode(original, width, height)));
        }

        return new ProcessedImage(variants, DominantColor(original));
    }

    /// <summary>
    /// Upper bound of a document photo's pixels before decoding (50 MP, more than any phone camera): a small file can
    /// describe a huge image, and decoding allocates four bytes per pixel - a child's upload must not exhaust the server.
    /// </summary>
    public const long MaxDocumentPixels = 50_000_000;

    /// <summary>
    /// Decodes a photo of a document (a homework page, B-761) and renders ONE WebP whose longest edge is at most
    /// <paramref name="longestEdge"/> - larger than <see cref="MediaPurpose.Full"/>, because handwriting has to stay readable.
    /// The EXIF orientation is applied to the pixels first (a phone stores an upright photo sideways plus a tag), then
    /// re-encoding drops every metadata block of the source (EXIF, location). Throws <see cref="ArgumentException"/> if the
    /// file is not a decodable image or has more than <see cref="MaxDocumentPixels"/> pixels.
    /// </summary>
    public RenderedVariant ProcessDocument(ReadOnlySpan<byte> source, int longestEdge)
    {
        using var data = SKData.CreateCopy(source);
        using var codec = SKCodec.Create(data) ?? throw new ArgumentException("The file could not be decoded as an image.");
        if ((long)codec.Info.Width * codec.Info.Height > MaxDocumentPixels)
            throw new ArgumentException($"The image has more than {MaxDocumentPixels / 1_000_000} megapixels.");
        using var decoded = SKBitmap.Decode(codec) ?? throw new ArgumentException("The file could not be decoded as an image.");
        using var original = Orient(decoded, codec.EncodedOrigin);
        var scale = Math.Min(1.0, (double)longestEdge / Math.Max(original.Width, original.Height));
        var width = Math.Max(1, (int)Math.Round(original.Width * scale));
        var height = Math.Max(1, (int)Math.Round(original.Height * scale));
        return new RenderedVariant(MediaPurpose.Full, width, height, Format, Encode(original, width, height));
    }

    /// <summary>
    /// The pixels as the EXIF orientation says they are meant to be seen. Always a new bitmap the caller disposes; the
    /// matrices map a source pixel (x, y) of a <c>w × h</c> image to its place in the upright one.
    /// </summary>
    private static SKBitmap Orient(SKBitmap source, SKEncodedOrigin origin)
    {
        float w = source.Width, h = source.Height;
        var matrix = origin switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),
            _ => SKMatrix.Identity,
        };
        // The four origins from LeftTop on turn the image by 90 degrees: width and height trade places.
        var swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom
            or SKEncodedOrigin.LeftBottom;
        var upright = new SKBitmap(swap ? source.Height : source.Width, swap ? source.Width : source.Height,
            source.ColorType, source.AlphaType);
        using var canvas = new SKCanvas(upright);
        canvas.SetMatrix(in matrix);
        using var image = SKImage.FromBitmap(source);
        // A turn by whole quarters maps pixel onto pixel: nearest sampling keeps the handwriting sharp.
        canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest));
        return upright;
    }

    private static byte[] Encode(SKBitmap original, int width, int height)
    {
        var info = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var scaled = original.Resize(info, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
            ?? throw new ArgumentException("The image could not be resized.");
        using var image = SKImage.FromBitmap(scaled);
        using var data = image.Encode(SKEncodedImageFormat.Webp, WebpQuality);
        return data.ToArray();
    }

    /// <summary>
    /// Dominant color as <c>#rrggbb</c> – determined by downscaling the image to 1×1
    /// (that's the average, and precise enough for a placeholder).
    /// </summary>
    private static string DominantColor(SKBitmap original)
    {
        var info = new SKImageInfo(1, 1, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var one = original.Resize(info, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        if (one is null) return "#cccccc";
        var c = one.GetPixel(0, 0);
        return $"#{c.Red:x2}{c.Green:x2}{c.Blue:x2}";
    }
}
