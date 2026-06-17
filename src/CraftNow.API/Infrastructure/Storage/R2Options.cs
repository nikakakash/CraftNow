namespace CraftNow.API.Infrastructure.Storage;

/// <summary>
/// Configuration for the Cloudflare R2 file-storage provider (S3-compatible).
/// Bound from the "FileStorage:R2" config section; only read when
/// FileStorage:Provider = "R2".
///
/// Non-secret values (AccountId, Bucket, PublicBaseUrl) live in appsettings.json.
/// Secrets (AccessKeyId, SecretAccessKey) come from env vars / user-secrets and
/// must never be committed. See docs/env-vars.md.
/// </summary>
public sealed class R2Options
{
    /// <summary>Cloudflare account id — the hex string in the dashboard URL.</summary>
    public string AccountId { get; set; } = "";

    /// <summary>R2 bucket name, e.g. "craftnow-uploads".</summary>
    public string Bucket { get; set; } = "";

    /// <summary>
    /// Public URL prefix files are served from — the R2 custom domain
    /// (e.g. "https://cdn.craftnow.ge") or the bucket's r2.dev URL.
    /// A trailing slash is tolerated.
    /// </summary>
    public string PublicBaseUrl { get; set; } = "";

    /// <summary>R2 API token Access Key ID. Secret.</summary>
    public string AccessKeyId { get; set; } = "";

    /// <summary>R2 API token Secret Access Key. Secret.</summary>
    public string SecretAccessKey { get; set; } = "";

    /// <summary>The S3 API endpoint derived from the account id.</summary>
    public string ServiceUrl => $"https://{AccountId}.r2.cloudflarestorage.com";

    /// <summary>True only when every value needed to talk to R2 is present.</summary>
    public bool IsComplete =>
        !string.IsNullOrWhiteSpace(AccountId) &&
        !string.IsNullOrWhiteSpace(Bucket) &&
        !string.IsNullOrWhiteSpace(PublicBaseUrl) &&
        !string.IsNullOrWhiteSpace(AccessKeyId) &&
        !string.IsNullOrWhiteSpace(SecretAccessKey);
}
