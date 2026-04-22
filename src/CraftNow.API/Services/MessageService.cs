using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Models.DTOs.Messaging;
using CraftNow.API.Models.Entities;

namespace CraftNow.API.Services;

public class MessageService : IMessageService
{
    private readonly ApplicationDbContext _db;

    public MessageService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<ConversationDto>> GetConversationsAsync(Guid userId)
    {
        var conversations = await _db.Conversations
            .Include(c => c.User1)
            .Include(c => c.User2)
            .Where(c => c.User1Id == userId || c.User2Id == userId)
            .OrderByDescending(c => c.LastMessageAt)
            .ToListAsync();

        var result = new List<ConversationDto>();

        foreach (var conv in conversations)
        {
            var otherUser = conv.User1Id == userId ? conv.User2 : conv.User1;

            var lastMessage = await _db.Messages
                .Where(m => m.ConversationId == conv.Id)
                .OrderByDescending(m => m.CreatedAt)
                .Select(m => m.Content)
                .FirstOrDefaultAsync();

            var unreadCount = await _db.Messages
                .CountAsync(m => m.ConversationId == conv.Id && m.SenderId != userId && !m.IsRead);

            result.Add(new ConversationDto
            {
                Id = conv.Id,
                OtherUserId = otherUser.Id,
                OtherUserName = otherUser.FullName,
                OtherUserPhoto = otherUser.ProfilePhotoUrl,
                LastMessage = lastMessage,
                LastMessageAt = conv.LastMessageAt,
                UnreadCount = unreadCount
            });
        }

        return result;
    }

    public async Task<(Guid conversationId, List<MessageDto> messages)> GetOrCreateConversationAsync(Guid userId, Guid otherUserId)
    {
        var conv = await FindConversationAsync(userId, otherUserId);

        if (conv == null)
        {
            var (u1, u2) = userId.CompareTo(otherUserId) < 0 ? (userId, otherUserId) : (otherUserId, userId);
            conv = new Conversation
            {
                Id = Guid.NewGuid(),
                User1Id = u1,
                User2Id = u2
            };
            _db.Conversations.Add(conv);
            await _db.SaveChangesAsync();
        }

        var messages = await _db.Messages
            .Where(m => m.ConversationId == conv.Id)
            .OrderBy(m => m.CreatedAt)
            .Include(m => m.Sender)
            .Select(m => new MessageDto
            {
                Id = m.Id,
                SenderId = m.SenderId,
                SenderName = m.Sender.FirstName + " " + m.Sender.LastName,
                Content = m.Content,
                CreatedAt = m.CreatedAt,
                IsRead = m.IsRead,
                IsSystem = m.IsSystem,
            })
            .ToListAsync();

        return (conv.Id, messages);
    }

    public async Task<MessageDto> SendMessageAsync(Guid senderId, Guid recipientId, string content, bool isSystem = false)
    {
        var conv = await FindConversationAsync(senderId, recipientId);

        if (conv == null)
        {
            var (u1, u2) = senderId.CompareTo(recipientId) < 0 ? (senderId, recipientId) : (recipientId, senderId);
            conv = new Conversation
            {
                Id = Guid.NewGuid(),
                User1Id = u1,
                User2Id = u2
            };
            _db.Conversations.Add(conv);
        }

        var message = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conv.Id,
            SenderId = senderId,
            Content = content,
            IsSystem = isSystem,
        };

        _db.Messages.Add(message);
        conv.LastMessageAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var sender = await _db.Users.FindAsync(senderId);

        return new MessageDto
        {
            Id = message.Id,
            SenderId = senderId,
            SenderName = sender?.FullName ?? string.Empty,
            Content = message.Content,
            CreatedAt = message.CreatedAt,
            IsRead = message.IsRead,
            IsSystem = message.IsSystem,
        };
    }

    public async Task<IMessageService.MarkAsReadResult> MarkAsReadAsync(Guid conversationId, Guid userId)
    {
        // D1: validate the caller is actually a participant. Without this,
        // user C could call MarkAsRead on conversation A↔B and the filter
        // `SenderId != C` would match every unread message in that conversation
        // (since C is in neither role), flipping B's unread badge to zero
        // without B ever having seen the message. Low-impact griefing + a
        // conversation-ID enumeration oracle — both closed here.
        var conversation = await _db.Conversations
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == conversationId);
        if (conversation is null)
            return IMessageService.MarkAsReadResult.NotFound;
        if (conversation.User1Id != userId && conversation.User2Id != userId)
            return IMessageService.MarkAsReadResult.Forbidden;

        await _db.Messages
            .Where(m => m.ConversationId == conversationId && m.SenderId != userId && !m.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsRead, true));
        return IMessageService.MarkAsReadResult.Ok;
    }

    public async Task<int> GetUnreadCountAsync(Guid userId)
    {
        return await _db.Messages
            .Where(m => m.SenderId != userId && !m.IsRead &&
                _db.Conversations
                    .Where(c => c.User1Id == userId || c.User2Id == userId)
                    .Select(c => c.Id)
                    .Contains(m.ConversationId))
            .CountAsync();
    }

    public async Task<ApplicationUser?> GetUserAsync(Guid userId)
    {
        return await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
    }

    public async Task<bool> IsAdminAsync(Guid userId)
    {
        return await _db.UserRoles
            .AnyAsync(ur => ur.UserId == userId && _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == "Admin"));
    }

    private async Task<Conversation?> FindConversationAsync(Guid userId, Guid otherUserId)
    {
        return await _db.Conversations.FirstOrDefaultAsync(c =>
            (c.User1Id == userId && c.User2Id == otherUserId) ||
            (c.User1Id == otherUserId && c.User2Id == userId));
    }
}
