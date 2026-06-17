using Amazon.S3;

namespace CraftNow.API.Infrastructure.Storage;

public static class FileStorageServiceCollectionExtensions
{
    /// <summary>
    /// Binds <see cref="IFileStorage"/> to the implementation selected by
    /// FileStorage:Provider. "Local" (default) writes to wwwroot/uploads;
    /// "R2" uploads to Cloudflare R2 (S3-compatible).
    /// </summary>
    public static IServiceCollection AddFileStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddMemoryCache();
        services.AddSingleton<UploadQuotaService>();
        services.AddSingleton<IImageProcessor, ImageSharpProcessor>();

        var provider = configuration["FileStorage:Provider"] ?? "Local";

        if (string.Equals(provider, "R2", StringComparison.OrdinalIgnoreCase))
        {
            var options = configuration.GetSection("FileStorage:R2").Get<R2Options>() ?? new R2Options();
            if (!options.IsComplete)
                throw new InvalidOperationException(
                    "FileStorage:Provider is 'R2' but the R2 configuration is incomplete. Required: " +
                    "FileStorage:R2:AccountId, Bucket, PublicBaseUrl, AccessKeyId, SecretAccessKey.");

            services.AddSingleton(options);
            services.AddSingleton<IAmazonS3>(_ =>
            {
                var config = new AmazonS3Config
                {
                    ServiceURL = options.ServiceUrl,
                    ForcePathStyle = true,        // R2 uses path-style addressing
                    AuthenticationRegion = "auto",
                };
                return new AmazonS3Client(options.AccessKeyId, options.SecretAccessKey, config);
            });
            services.AddSingleton<IFileStorage, R2FileStorage>();
        }
        else
        {
            services.AddSingleton<IFileStorage, LocalFileStorage>();
        }

        return services;
    }
}
