using CraftNow.API.Models.DTOs.Messaging;
using CraftNow.API.Models.Entities;

namespace CraftNow.API.Services;

public interface IMessageService
{
    /// <summary>
    /// D1: outcome of a <see cref="MarkAsReadAsync"/> call. The controller
    /// translates <see cref="NotFound"/> + <see cref="Forbidden"/> into HTTP
    /// status codes; the SignalR hub silent-returns on anything non-OK.
    /// </summary>
    public enum MarkAsReadResult { Ok, NotFound, Forbidden }

    Task<List<ConversationDto>> GetConversationsAsync(Guid userId, CancellationToken ct = default);
    Task<(Guid conversationId, List<MessageDto> messages)> GetOrCreateConversationAsync(Guid userId, Guid otherUserId, CancellationToken ct = default);
    /// <summary>
    /// <paramref name="isSystem"/> flags the message as a platform/admin
    /// broadcast. Set only by AdminController for verification decisions —
    /// never by the user-facing messaging controller.
    /// </summary>
    Task<MessageDto> SendMessageAsync(Guid senderId, Guid recipientId, string content, bool isSystem = false, CancellationToken ct = default);
    /// <summary>
    /// D1: only a participant in the conversation may mark it read. Returns
    /// <see cref="MarkAsReadResult.Forbidden"/> for non-participants so
    /// outsiders can't use this endpoint as a griefing / enumeration tool.
    /// </summary>
    Task<MarkAsReadResult> MarkAsReadAsync(Guid conversationId, Guid userId, CancellationToken ct = default);
    Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct = default);
    Task<ApplicationUser?> GetUserAsync(Guid userId, CancellationToken ct = default);
    Task<bool> IsAdminAsync(Guid userId, CancellationToken ct = default);
}
