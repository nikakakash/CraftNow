using Amazon.S3;
using Amazon.S3.Model;

namespace CraftNow.API.Infrastructure.Storage;

/// <summary>
/// Cloudflare R2 storage (S3-compatible). Uploads objects under
/// {folder}/{guid}{ext} and returns a public URL built from
/// <see cref="R2Options.PublicBaseUrl"/> (the R2 custom domain or r2.dev URL).
///
/// R2 quirks handled here:
///   * <c>DisablePayloadSigning</c> — R2 rejects AWS's aws-chunked streaming
///     payload signature, so we disable it on upload.
///   * Flexible checksums — recent AWS SDK versions attach CRC checksums by
///     default, which R2 rejects with a 400. Disable them in production via
///     env vars AWS_REQUEST_CHECKSUM_CALCULATION=when_required and
///     AWS_RESPONSE_CHECKSUM_VALIDATION=when_required (see docs/env-vars.md).
/// </summary>
public sealed class R2FileStorage : IFileStorage
{
    private readonly IAmazonS3 _s3;
    private readonly R2Options _options;

    public R2FileStorage(IAmazonS3 s3, R2Options options)
    {
        _s3 = s3;
        _options = options;
    }

    public async Task<FileStorageResult> SaveAsync(
        Stream content,
        string fileName,
        string contentType,
        string folder,
        bool disposeStream = false,
        CancellationToken cancellationToken = default)
    {
        var ext = Path.GetExtension(fileName);
        var storageKey = $"{folder}/{Guid.NewGuid()}{ext}";

        var request = new PutObjectRequest
        {
            BucketName = _options.Bucket,
            Key = storageKey,
            InputStream = content,
            ContentType = contentType,
            DisablePayloadSigning = true,
            // We honour the disposeStream contract ourselves below; don't let
            // the SDK close a stream the caller still owns.
            AutoCloseStream = false,
        };

        await _s3.PutObjectAsync(request, cancellationToken);

        if (disposeStream) await content.DisposeAsync();

        var url = $"{_options.PublicBaseUrl.TrimEnd('/')}/{storageKey}";
        return new FileStorageResult(url, storageKey);
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
        => _s3.DeleteObjectAsync(_options.Bucket, storageKey, cancellationToken);
}
