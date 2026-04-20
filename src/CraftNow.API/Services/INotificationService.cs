using CraftNow.API.Models.DTOs;
using CraftNow.API.Models.Entities;

namespace CraftNow.API.Services;

/// <summary>
/// Delivers in-app notifications (persisted to DB) and optionally a
/// transactional email via <see cref="Infrastructure.Email.IEmailSender"/>.
/// Email delivery is best-effort — if the current provider is the dev
/// ConsoleEmailSender, it just logs. The in-app record is always written.
/// </summary>
public interface INotificationService
{
    /// <summary>Create an in-app notification and push it live via SignalR.</summary>
    Task<Notification> NotifyAsync(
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
        CancellationToken ct = default);

    Task<List<Notification>> GetForUserAsync(Guid userId, int take = 50, CancellationToken ct = default);

    Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct = default);

    Task MarkReadAsync(Guid userId, Guid notificationId, CancellationToken ct = default);

    Task MarkAllReadAsync(Guid userId, CancellationToken ct = default);
}
