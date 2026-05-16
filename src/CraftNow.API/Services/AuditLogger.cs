using CraftNow.API.Data;
using CraftNow.API.Models.Entities;

namespace CraftNow.API.Services;

public class AuditLogger : IAuditLogger
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<AuditLogger> _logger;

    public AuditLogger(ApplicationDbContext db, ILogger<AuditLogger> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task LogAsync(
        Guid adminId,
        string adminEmail,
        string action,
        string targetType,
        Guid? targetId = null,
        string? details = null,
        string? ip = null,
        CancellationToken ct = default)
    {
        try
        {
            _db.AdminActions.Add(new AdminAction
            {
                AdminId = adminId,
                AdminEmail = adminEmail,
                Action = action,
                TargetType = targetType,
                TargetId = targetId,
                Details = Truncate(details, 2000),
                Ip = ip
            });
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            // Audit failures must never break the primary operation — but we want to see them.
            _logger.LogError(ex, "Failed to write audit entry {Action} on {TargetType}/{TargetId}",
                action, targetType, targetId);
        }
    }

    private static string? Truncate(string? s, int max)
        => string.IsNullOrEmpty(s) ? s : (s.Length <= max ? s : s[..max]);
}
