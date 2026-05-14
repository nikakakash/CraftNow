using System.Text.Json;
using CraftNow.API.Data;
using CraftNow.API.Hubs;
using CraftNow.API.Infrastructure.Email;
using CraftNow.API.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CraftNow.API.Services;

public class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _db;
    private readonly IHubContext<ChatHub> _hub;
    private readonly IEmailSender _email;
    private readonly UserManager<ApplicationUser> _users;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        ApplicationDbContext db,
        IHubContext<ChatHub> hub,
        IEmailSender email,
        UserManager<ApplicationUser> users,
        ILogger<NotificationService> logger)
    {
        _db = db;
        _hub = hub;
        _email = email;
        _users = users;
        _logger = logger;
    }

    public async Task<Notification> NotifyAsync(
        Guid userId,
        string type,
        string title,
        string? body = null,
        string? link = null,
        object? metadata = null,
        bool alsoEmail = false,
        string? emailSubject = null,
        string? emailHtmlBody = null,
        string? emailTextBody = null,
        CancellationToken ct = default)
    {
        var entity = new Notification
        {
            UserId = userId,
            Type = type,
            Title = title,
            Body = body,
            Link = link,
            MetadataJson = metadata is null ? null : JsonSerializer.Serialize(metadata),
        };
        _db.Notifications.Add(entity);
        await _db.SaveChangesAsync(ct);

        try
        {
            await _hub.Clients.User(userId.ToString()).SendAsync("NotificationReceived", new
            {
                id = entity.Id,
                type = entity.Type,
                title = entity.Title,
                body = entity.Body,
                link = entity.Link,
                createdAt = entity.CreatedAt,
                isRead = entity.IsRead
            }, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to push real-time notification {NotificationId} to user {UserId}", entity.Id, userId);
        }

        if (alsoEmail)
        {
            try
            {
                var user = await _users.FindByIdAsync(userId.ToString());
                if (user?.Email is { Length: > 0 } addr)
                {
                    await _email.SendAsync(new EmailMessage
                    {
                        ToAddress = addr,
                        ToName = user.FullName,
                        Subject = emailSubject ?? title,
                        HtmlBody = emailHtmlBody ?? $"<p>{System.Net.WebUtility.HtmlEncode(body ?? title)}</p>",
                        TextBody = emailTextBody ?? body ?? title,
                        Template = type
                    }, ct);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send notification email to user {UserId}", userId);
            }
        }

        return entity;
    }

    public Task<List<Notification>> GetForUserAsync(Guid userId, int take = 50, CancellationToken ct = default) =>
        _db.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(Math.Clamp(take, 1, 200))
            .ToListAsync(ct);

    public Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct = default) =>
        _db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead, ct);

    public async Task MarkReadAsync(Guid userId, Guid notificationId, CancellationToken ct = default)
    {
        var row = await _db.Notifications.FirstOrDefaultAsync(
            n => n.Id == notificationId && n.UserId == userId, ct);
        if (row is null || row.IsRead) return;
        row.IsRead = true;
        row.ReadAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task MarkAllReadAsync(Guid userId, CancellationToken ct = default)
    {
        // Prefer ExecuteUpdateAsync — single UPDATE statement, no entity
        // materialisation. Falls back to the original load-and-save path for
        // providers that don't support it (e.g. EF InMemory in tests).
        try
        {
            await _db.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(n => n.IsRead, true)
                    .SetProperty(n => n.ReadAt, DateTime.UtcNow), ct);
        }
        catch (InvalidOperationException)
        {
            // InMemory provider throws InvalidOperationException for
            // ExecuteUpdateAsync. Fall back to tracked-entity update.
            var now = DateTime.UtcNow;
            var rows = await _db.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ToListAsync(ct);
            foreach (var r in rows)
            {
                r.IsRead = true;
                r.ReadAt = now;
            }
            if (rows.Count > 0) await _db.SaveChangesAsync(ct);
        }
    }
}
