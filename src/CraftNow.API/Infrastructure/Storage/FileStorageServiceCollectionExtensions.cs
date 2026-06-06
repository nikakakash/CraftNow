namespace CraftNow.API.Infrastructure.Storage;

public static class FileStorageServiceCollectionExtensions
{
    /// <summary>
    /// Binds <see cref="IFileStorage"/> to the implementation selected by FileStorage:Provider.
    /// Default is "Local" (wwwroot/uploads).
    /// </summary>
    public static IServiceCollection AddFileStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddMemoryCache();
        services.AddSingleton<UploadQuotaService>();
        services.AddSingleton<IImageProcessor, ImageSharpProcessor>();
        services.AddSingleton<IFileStorage, LocalFileStorage>();

        return services;
    }
}
