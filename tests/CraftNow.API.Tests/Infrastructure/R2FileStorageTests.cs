using Amazon.S3;
using Amazon.S3.Model;
using CraftNow.API.Infrastructure.Storage;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace CraftNow.API.Tests.Infrastructure;

public class R2FileStorageTests
{
    private static R2Options Options() => new()
    {
        AccountId = "acct123",
        Bucket = "craftnow-uploads",
        PublicBaseUrl = "https://cdn.craftnow.ge",
        AccessKeyId = "ak",
        SecretAccessKey = "sk",
    };

    private static Mock<IAmazonS3> S3WithPutSucceeding(Action<PutObjectRequest>? capture = null)
    {
        var s3 = new Mock<IAmazonS3>();
        s3.Setup(x => x.PutObjectAsync(It.IsAny<PutObjectRequest>(), It.IsAny<CancellationToken>()))
            .Callback<PutObjectRequest, CancellationToken>((r, _) => capture?.Invoke(r))
            .ReturnsAsync(new PutObjectResponse());
        return s3;
    }

    [Fact]
    public async Task SaveAsync_UploadsUnderFolderAndReturnsPublicUrl()
    {
        PutObjectRequest? captured = null;
        var s3 = S3WithPutSucceeding(r => captured = r);
        var storage = new R2FileStorage(s3.Object, Options());
        await using var content = new MemoryStream(new byte[] { 1, 2, 3 });

        var result = await storage.SaveAsync(content, "upload.jpg", "image/jpeg", "jobs");

        captured.Should().NotBeNull();
        captured!.BucketName.Should().Be("craftnow-uploads");
        captured.Key.Should().StartWith("jobs/").And.EndWith(".jpg");
        captured.ContentType.Should().Be("image/jpeg");
        captured.DisablePayloadSigning.Should().BeTrue();

        result.StorageKey.Should().Be(captured.Key);
        result.Url.Should().Be($"https://cdn.craftnow.ge/{captured.Key}");
    }

    [Fact]
    public async Task SaveAsync_GeneratesUniqueKeysPerCall()
    {
        var keys = new List<string>();
        var s3 = S3WithPutSucceeding(r => keys.Add(r.Key));
        var storage = new R2FileStorage(s3.Object, Options());

        await storage.SaveAsync(new MemoryStream(new byte[] { 1 }), "a.png", "image/png", "jobs", disposeStream: true);
        await storage.SaveAsync(new MemoryStream(new byte[] { 1 }), "a.png", "image/png", "jobs", disposeStream: true);

        keys.Should().HaveCount(2);
        keys[0].Should().NotBe(keys[1]);
    }

    [Fact]
    public async Task SaveAsync_TrimsTrailingSlashFromPublicBaseUrl()
    {
        var s3 = S3WithPutSucceeding();
        var opts = Options();
        opts.PublicBaseUrl = "https://cdn.craftnow.ge/";
        var storage = new R2FileStorage(s3.Object, opts);
        await using var content = new MemoryStream(new byte[] { 9 });

        var result = await storage.SaveAsync(content, "x.png", "image/png", "profiles");

        result.Url.Should().Be($"https://cdn.craftnow.ge/{result.StorageKey}");
        result.Url.Should().NotContain(".ge//");
    }

    [Fact]
    public async Task SaveAsync_DisposesStream_WhenRequested()
    {
        var s3 = S3WithPutSucceeding();
        var storage = new R2FileStorage(s3.Object, Options());
        var content = new MemoryStream(new byte[] { 1 });

        await storage.SaveAsync(content, "x.png", "image/png", "jobs", disposeStream: true);

        content.Invoking(c => _ = c.Position).Should().Throw<ObjectDisposedException>();
    }

    [Fact]
    public async Task SaveAsync_LeavesStreamOpen_WhenNotRequested()
    {
        var s3 = S3WithPutSucceeding();
        var storage = new R2FileStorage(s3.Object, Options());
        await using var content = new MemoryStream(new byte[] { 1 });

        await storage.SaveAsync(content, "x.png", "image/png", "jobs", disposeStream: false);

        content.Invoking(c => _ = c.Position).Should().NotThrow();
    }

    [Fact]
    public async Task DeleteAsync_DeletesByKeyFromBucket()
    {
        var s3 = new Mock<IAmazonS3>();
        s3.Setup(x => x.DeleteObjectAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DeleteObjectResponse());
        var storage = new R2FileStorage(s3.Object, Options());

        await storage.DeleteAsync("jobs/abc.jpg");

        s3.Verify(
            x => x.DeleteObjectAsync("craftnow-uploads", "jobs/abc.jpg", It.IsAny<CancellationToken>()),
            Times.Once);
    }
}

public class FileStorageServiceCollectionExtensionsTests
{
    private static IConfiguration Config(Dictionary<string, string?> values)
        => new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    private static readonly Dictionary<string, string?> FullR2 = new()
    {
        ["FileStorage:Provider"] = "R2",
        ["FileStorage:R2:AccountId"] = "acct",
        ["FileStorage:R2:Bucket"] = "bucket",
        ["FileStorage:R2:PublicBaseUrl"] = "https://cdn.craftnow.ge",
        ["FileStorage:R2:AccessKeyId"] = "ak",
        ["FileStorage:R2:SecretAccessKey"] = "sk",
    };

    [Fact]
    public void AddFileStorage_DefaultsToLocalProvider()
    {
        var services = new ServiceCollection();
        services.AddFileStorage(Config(new() { ["FileStorage:Provider"] = "Local" }));

        var descriptor = services.Single(d => d.ServiceType == typeof(IFileStorage));
        descriptor.ImplementationType.Should().Be(typeof(LocalFileStorage));
    }

    [Fact]
    public void AddFileStorage_SelectsR2_WhenConfiguredAndComplete()
    {
        var services = new ServiceCollection();
        services.AddFileStorage(Config(FullR2));

        var descriptor = services.Single(d => d.ServiceType == typeof(IFileStorage));
        descriptor.ImplementationType.Should().Be(typeof(R2FileStorage));
    }

    [Fact]
    public void AddFileStorage_Throws_WhenR2ConfigIncomplete()
    {
        var services = new ServiceCollection();
        var act = () => services.AddFileStorage(Config(new()
        {
            ["FileStorage:Provider"] = "R2",
            ["FileStorage:R2:AccountId"] = "acct",
            // bucket / url / keys missing
        }));

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*R2 configuration is incomplete*");
    }
}
