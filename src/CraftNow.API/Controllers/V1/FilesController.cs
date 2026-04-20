using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using CraftNow.API.Infrastructure.Storage;

namespace CraftNow.API.Controllers.V1;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
[EnableRateLimiting("upload")]
public class FilesController : ControllerBase
{
    private const long MaxBytes = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedFolders = new(StringComparer.OrdinalIgnoreCase)
    {
        "profiles", "jobs", "verifications", "portfolio"
    };

    private readonly IFileStorage _storage;
    private readonly IImageProcessor _imageProcessor;
    private readonly UploadQuotaService _quota;
    private readonly ILogger<FilesController> _logger;

    public FilesController(
        IFileStorage storage,
        IImageProcessor imageProcessor,
        UploadQuotaService quota,
        ILogger<FilesController> logger)
    {
        _storage = storage;
        _imageProcessor = imageProcessor;
        _quota = quota;
        _logger = logger;
    }

    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxBytes + 1024 * 1024)]
    public async Task<ActionResult> Upload(
        IFormFile file,
        [FromQuery] string type = "jobs")
    {
        var ct = HttpContext.RequestAborted;

        if (file is null || file.Length == 0)
            return BadRequest(new { error = "No file provided." });

        if (file.Length > MaxBytes)
            return BadRequest(new { error = "File size exceeds 5MB limit." });

        if (!AllowedFolders.Contains(type))
            return BadRequest(new { error = "Type must be 'profiles', 'jobs', 'verifications', or 'portfolio'." });

        if (!_quota.TryReserve(User, out var remaining))
            return StatusCode(StatusCodes.Status429TooManyRequests, new
            {
                error = $"Daily upload limit of {UploadQuotaService.DailyLimit} files reached. Try again tomorrow."
            });

        // Buffer the upload so we can peek at magic bytes + hand a seekable stream to ImageSharp.
        await using var source = file.OpenReadStream();
        using var ms = new MemoryStream();
        await source.CopyToAsync(ms, ct);

        var kind = await FileContentValidator.DetectAsync(ms, ct);
        if (kind == FileContentValidator.DetectedFileKind.Unknown)
            return BadRequest(new { error = "Unsupported file type. Allowed: JPEG, PNG, WEBP, GIF, PDF." });

        var declaredExt = Path.GetExtension(file.FileName).ToLowerInvariant();
        var detectedExt = FileContentValidator.ExtensionFor(kind);
        var extensionsMatch = declaredExt == detectedExt
            || (declaredExt == ".jpeg" && detectedExt == ".jpg");
        if (!extensionsMatch)
        {
            _logger.LogWarning(
                "Upload rejected: declared extension {Declared} does not match detected content kind {Detected}.",
                declaredExt, kind);
            return BadRequest(new { error = "File extension does not match file content." });
        }

        // Images go through ImageSharp to strip EXIF/IPTC/XMP; PDFs pass through.
        ms.Position = 0;
        Stream uploadStream = FileContentValidator.IsImage(kind)
            ? await _imageProcessor.StripMetadataAsync(ms, kind, ct)
            : ms;

        var contentType = FileContentValidator.ContentTypeFor(kind);
        var fileName = $"upload{detectedExt}";
        var result = await _storage.SaveAsync(uploadStream, fileName, contentType, type, disposeStream: false, ct);

        _logger.LogInformation(
            "File uploaded: user={User} type={Type} size={Size}B kind={Kind} key={Key} quotaRemaining={Remaining}",
            User.Identity?.Name, type, file.Length, kind, result.StorageKey, remaining);

        return Ok(new { url = result.Url, quotaRemaining = remaining });
    }
}
