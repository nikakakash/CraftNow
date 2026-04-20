using Microsoft.AspNetCore.Http;

namespace CraftNow.API.Infrastructure.Storage;

/// <summary>
/// Default file storage: writes under wwwroot/uploads/{folder}/{guid}{ext}.
/// Returned URL is absolute (scheme + host + path) so the frontend can use it
/// directly regardless of hosting path.
/// </summary>
public sealed class LocalFileStorage : IFileStorage
{
    private readonly IWebHostEnvironment _env;
    private readonly IHttpContextAccessor _httpContext;

    public LocalFileStorage(IWebHostEnvironment env, IHttpContextAccessor httpContext)
    {
        _env = env;
        _httpContext = httpContext;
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
        var safeName = $"{Guid.NewGuid()}{ext}";
        var folderPath = Path.Combine(_env.WebRootPath, "uploads", folder);
        Directory.CreateDirectory(folderPath);

        var fullPath = Path.Combine(folderPath, safeName);
        await using (var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write))
        {
            await content.CopyToAsync(fs, cancellationToken);
        }

        if (disposeStream) await content.DisposeAsync();

        var request = _httpContext.HttpContext?.Request
            ?? throw new InvalidOperationException("LocalFileStorage requires an active HttpContext.");

        var url = $"{request.Scheme}://{request.Host}/uploads/{folder}/{safeName}";
        var storageKey = $"{folder}/{safeName}";

        return new FileStorageResult(url, storageKey);
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var fullPath = Path.Combine(_env.WebRootPath, "uploads", storageKey);
        if (File.Exists(fullPath))
            File.Delete(fullPath);
        return Task.CompletedTask;
    }
}
