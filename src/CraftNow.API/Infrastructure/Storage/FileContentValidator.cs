namespace CraftNow.API.Infrastructure.Storage;

/// <summary>
/// Magic-byte sniffing for uploaded files. Extension checks alone are trivially spoofable;
/// this inspects the first bytes and matches known file signatures.
/// </summary>
public static class FileContentValidator
{
    public enum DetectedFileKind
    {
        Unknown,
        Jpeg,
        Png,
        WebP,
        Gif,
        Pdf
    }

    /// <summary>Peeks at the first bytes of <paramref name="stream"/> (rewinding to position 0 after).</summary>
    public static async Task<DetectedFileKind> DetectAsync(Stream stream, CancellationToken ct = default)
    {
        if (!stream.CanSeek)
            throw new ArgumentException("Stream must be seekable to inspect magic bytes.", nameof(stream));

        var buffer = new byte[12];
        var originalPosition = stream.Position;
        stream.Position = 0;
        var read = await stream.ReadAsync(buffer.AsMemory(0, 12), ct);
        stream.Position = originalPosition;

        if (read < 4) return DetectedFileKind.Unknown;

        // JPEG: FF D8 FF
        if (buffer[0] == 0xFF && buffer[1] == 0xD8 && buffer[2] == 0xFF) return DetectedFileKind.Jpeg;

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (read >= 8 &&
            buffer[0] == 0x89 && buffer[1] == 0x50 && buffer[2] == 0x4E && buffer[3] == 0x47 &&
            buffer[4] == 0x0D && buffer[5] == 0x0A && buffer[6] == 0x1A && buffer[7] == 0x0A)
            return DetectedFileKind.Png;

        // WEBP: "RIFF" .... "WEBP"
        if (read >= 12 &&
            buffer[0] == 0x52 && buffer[1] == 0x49 && buffer[2] == 0x46 && buffer[3] == 0x46 &&
            buffer[8] == 0x57 && buffer[9] == 0x45 && buffer[10] == 0x42 && buffer[11] == 0x50)
            return DetectedFileKind.WebP;

        // GIF: "GIF8"
        if (buffer[0] == 0x47 && buffer[1] == 0x49 && buffer[2] == 0x46 && buffer[3] == 0x38)
            return DetectedFileKind.Gif;

        // PDF: "%PDF"
        if (buffer[0] == 0x25 && buffer[1] == 0x50 && buffer[2] == 0x44 && buffer[3] == 0x46)
            return DetectedFileKind.Pdf;

        return DetectedFileKind.Unknown;
    }

    public static string ContentTypeFor(DetectedFileKind kind) => kind switch
    {
        DetectedFileKind.Jpeg => "image/jpeg",
        DetectedFileKind.Png => "image/png",
        DetectedFileKind.WebP => "image/webp",
        DetectedFileKind.Gif => "image/gif",
        DetectedFileKind.Pdf => "application/pdf",
        _ => "application/octet-stream"
    };

    public static string ExtensionFor(DetectedFileKind kind) => kind switch
    {
        DetectedFileKind.Jpeg => ".jpg",
        DetectedFileKind.Png => ".png",
        DetectedFileKind.WebP => ".webp",
        DetectedFileKind.Gif => ".gif",
        DetectedFileKind.Pdf => ".pdf",
        _ => string.Empty
    };

    public static bool IsImage(DetectedFileKind kind) => kind is
        DetectedFileKind.Jpeg or DetectedFileKind.Png or DetectedFileKind.WebP or DetectedFileKind.Gif;
}
