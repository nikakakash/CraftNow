using CraftNow.API.Models.DTOs.Messaging;

namespace CraftNow.API.Services;

public interface IMessageService
{
    Task<List<ConversationDto>> GetConversationsAsync(Guid userId);
    Task<(Guid conversationId, List<MessageDto> messages)> GetOrCreateConversationAsync(Guid userId, Guid otherUserId);
    Task<MessageDto> SendMessageAsync(Guid senderId, Guid recipientId, string content);
    Task MarkAsReadAsync(Guid conversationId, Guid userId);
    Task<int> GetUnreadCountAsync(Guid userId);
}
