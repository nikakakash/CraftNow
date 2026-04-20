using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;

namespace CraftNow.API.Infrastructure.Storage;

/// <summary>
/// <see cref="IImageProcessor"/> backed by ImageSharp. Loads the source, zeros out
/// every metadata profile, and re-encodes into the same format. GIFs bypass
/// re-encoding entirely (see interface docs).
/// </summary>
public sealed class ImageSharpProcessor : IImageProcessor
{
    public async Task<Stream> StripMetadataAsync(
        Stream source,
        FileContentValidator.DetectedFileKind kind,
        CancellationToken ct)
    {
        var output = new MemoryStream();

        if (kind == FileContentValidator.DetectedFileKind.Gif)
        {
            source.Position = 0;
            await source.CopyToAsync(output, ct);
            output.Position = 0;
            return output;
        }

        source.Position = 0;
        using var image = await Image.LoadAsync(source, ct);

        image.Metadata.ExifProfile = null;
        image.Metadata.IptcProfile = null;
        image.Metadata.XmpProfile = null;

        switch (kind)
        {
            case FileContentValidator.DetectedFileKind.Jpeg:
                await image.SaveAsJpegAsync(output, new JpegEncoder { Quality = 90 }, ct);
                break;
            case FileContentValidator.DetectedFileKind.Png:
                await image.SaveAsPngAsync(output, new PngEncoder(), ct);
                break;
            case FileContentValidator.DetectedFileKind.WebP:
                await image.SaveAsWebpAsync(output, new WebpEncoder(), ct);
                break;
            default:
                // Non-image kind arrived here by accident — just pass the bytes through.
                source.Position = 0;
                await source.CopyToAsync(output, ct);
                break;
        }

        output.Position = 0;
        return output;
    }
}
