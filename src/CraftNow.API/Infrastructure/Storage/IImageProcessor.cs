namespace CraftNow.API.Infrastructure.Storage;

/// <summary>
/// Re-encodes an image through a pixel-only pipeline to strip EXIF / IPTC / XMP
/// metadata (camera GPS, device serials, editing history) before storage.
/// </summary>
public interface IImageProcessor
{
    /// <summary>
    /// Re-encode <paramref name="source"/> as <paramref name="kind"/> with all metadata
    /// profiles removed. Returns a new seekable stream positioned at 0. The caller retains
    /// ownership of <paramref name="source"/>; the returned stream is the caller's to dispose.
    /// GIFs are copied through unchanged — ImageSharp re-encoding would drop animation.
    /// </summary>
    Task<Stream> StripMetadataAsync(
        Stream source,
        FileContentValidator.DetectedFileKind kind,
        CancellationToken ct);
}
