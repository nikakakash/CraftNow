using CraftNow.API.Models.DTOs.Messaging;
using CraftNow.API.Models.Entities;

namespace CraftNow.API.Services;

public interface IMessageService
{
    Task<List<ConversationDto>> GetConversationsAsync(Guid userId);
    Task<(Guid conversationId, List<MessageDto> messages)> GetOrCreateConversationAsync(Guid userId, Guid otherUserId);
    /// <summary>
    /// <paramref name="isSystem"/> flags the message as a platform/admin
    /// broadcast. Set only by AdminController for verification decisions —
    /// never by the user-facing messaging controller.
    /// </summary>
    Task<MessageDto> SendMessageAsync(Guid senderId, Guid recipientId, string content, bool isSystem = false);
    Task MarkAsReadAsync(Guid conversationId, Guid userId);
    Task<int> GetUnreadCountAsync(Guid userId);
    Task<ApplicationUser?> GetUserAsync(Guid userId);
    Task<bool> IsAdminAsync(Guid userId);
}
