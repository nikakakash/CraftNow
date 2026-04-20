namespace CraftNow.API.Infrastructure.Storage;

public static class FileStorageServiceCollectionExtensions
{
    /// <summary>
    /// Binds <see cref="IFileStorage"/> to the implementation selected by FileStorage:Provider.
    /// Default is "Local" (wwwroot/uploads). Set to "AzureBlob" in production.
    /// </summary>
    public static IServiceCollection AddFileStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var provider = configuration["FileStorage:Provider"] ?? "Local";

        services.AddHttpContextAccessor();
        services.AddMemoryCache();
        services.AddSingleton<UploadQuotaService>();
        services.AddSingleton<IImageProcessor, ImageSharpProcessor>();

        switch (provider)
        {
            case "AzureBlob":
                var opts = new AzureBlobFileStorageOptions();
                configuration.GetSection("FileStorage:AzureBlob").Bind(opts);
                services.AddSingleton(opts);
                services.AddSingleton<IFileStorage, AzureBlobFileStorage>();
                break;

            case "Local":
            default:
                services.AddSingleton<IFileStorage, LocalFileStorage>();
                break;
        }

        return services;
    }
}
