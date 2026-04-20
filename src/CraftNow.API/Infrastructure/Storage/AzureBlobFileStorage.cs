namespace CraftNow.API.Infrastructure.Storage;

/// <summary>
/// Azure Blob Storage implementation of <see cref="IFileStorage"/>. Stub.
///
/// Activate by setting in config:
///   FileStorage__Provider=AzureBlob
///   FileStorage__AzureBlob__ConnectionString=DefaultEndpointsProtocol=https;AccountName=...;AccountKey=...
///   FileStorage__AzureBlob__ContainerName=craftnow-uploads
///   FileStorage__AzureBlob__PublicBaseUrl=https://&lt;account&gt;.blob.core.windows.net/craftnow-uploads
///
/// To finish the implementation:
///   1. Add the NuGet package:  dotnet add package Azure.Storage.Blobs
///   2. Inject <c>BlobServiceClient</c> from DI, or construct one from the connection string here.
///   3. Implement <see cref="SaveAsync"/> using <c>BlobContainerClient.UploadBlobAsync</c>.
///   4. Set content-type via <c>BlobHttpHeaders</c>.
///   5. Make the container blob-level public (or generate SAS URLs in <see cref="SaveAsync"/>).
///   6. Remove the <see cref="NotImplementedException"/> below.
/// </summary>
public sealed class AzureBlobFileStorage : IFileStorage
{
    private readonly AzureBlobFileStorageOptions _options;

    public AzureBlobFileStorage(AzureBlobFileStorageOptions options)
    {
        _options = options;
        if (string.IsNullOrWhiteSpace(_options.ConnectionString))
            throw new InvalidOperationException(
                "FileStorage__AzureBlob__ConnectionString is required when FileStorage__Provider=AzureBlob.");
        if (string.IsNullOrWhiteSpace(_options.ContainerName))
            throw new InvalidOperationException(
                "FileStorage__AzureBlob__ContainerName is required when FileStorage__Provider=AzureBlob.");
    }

    public Task<FileStorageResult> SaveAsync(
        Stream content,
        string fileName,
        string contentType,
        string folder,
        bool disposeStream = false,
        CancellationToken cancellationToken = default)
    {
        // TODO(azure): upload `content` to `{_options.ContainerName}/{folder}/{guid}{ext}` using BlobServiceClient.
        throw new NotImplementedException(
            "AzureBlobFileStorage.SaveAsync is a stub. Add Azure.Storage.Blobs and implement.");
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        // TODO(azure): delete blob at storageKey from the configured container.
        throw new NotImplementedException(
            "AzureBlobFileStorage.DeleteAsync is a stub. Add Azure.Storage.Blobs and implement.");
    }
}

public sealed class AzureBlobFileStorageOptions
{
    public string? ConnectionString { get; set; }
    public string? ContainerName { get; set; }
    public string? PublicBaseUrl { get; set; }
}
