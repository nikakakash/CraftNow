namespace CraftNow.API.Infrastructure.Storage;

/// <summary>
/// File-storage abstraction. Implementations must be safe to call from any controller/service.
///
/// Two implementations ship with the app:
///   * <see cref="LocalFileStorage"/> — writes to wwwroot/uploads, returns a URL relative to the current Request host. Default.
///   * <see cref="AzureBlobFileStorage"/> — writes to an Azure Blob container. Stub; drop in BlobServiceClient + config.
/// </summary>
public interface IFileStorage
{
    /// <summary>
    /// Persists the stream content and returns a URL the browser can GET.
    /// </summary>
    /// <param name="content">Stream positioned at 0. The implementation owns disposing it only if <paramref name="disposeStream"/> is true.</param>
    /// <param name="fileName">Base filename (including extension). Implementation may prefix with a GUID to avoid collisions.</param>
    /// <param name="contentType">MIME type, e.g. "image/png".</param>
    /// <param name="folder">Logical folder/category, e.g. "profiles", "jobs", "portfolio", "verifications".</param>
    /// <param name="disposeStream">If true, the implementation disposes the stream when done.</param>
    Task<FileStorageResult> SaveAsync(
        Stream content,
        string fileName,
        string contentType,
        string folder,
        bool disposeStream = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the file by its storage key (folder + filename).
    /// </summary>
    Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default);
}

public sealed record FileStorageResult(string Url, string StorageKey);
