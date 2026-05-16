namespace CraftNow.API.Services;

public interface IAuditLogger
{
    /// <summary>
    /// Append a single admin action to the audit trail. Silent-failing: audit writes must
    /// never break the user-facing operation they're observing.
    /// </summary>
    Task LogAsync(
        Guid adminId,
        string adminEmail,
        string action,
        string targetType,
        Guid? targetId = null,
        string? details = null,
        string? ip = null,
        CancellationToken ct = default);
}
