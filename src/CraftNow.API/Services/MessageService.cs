using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Models.DTOs.Messaging;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public class MessageService : IMessageService
{
    private readonly ApplicationDbContext _db;

    public MessageService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<ConversationDto>> GetConversationsAsync(Guid userId, CancellationToken ct = default)
    {
        var result = await _db.Conversations
            .Where(c => c.User1Id == userId || c.User2Id == userId)
            .OrderByDescending(c => c.LastMessageAt)
            .Select(c => new ConversationDto
            {
                Id = c.Id,
                OtherUserId = c.User1Id == userId ? c.User2Id : c.User1Id,
                OtherUserName = c.User1Id == userId ? c.User2.FullName : c.User1.FullName,
                OtherUserPhoto = c.User1Id == userId ? c.User2.ProfilePhotoUrl : c.User1.ProfilePhotoUrl,
                LastMessage = c.Messages.OrderByDescending(m => m.CreatedAt).Select(m => m.Content).FirstOrDefault(),
                LastMessageAt = c.LastMessageAt,
                UnreadCount = c.Messages.Count(m => m.SenderId != userId && !m.IsRead),
            })
            .ToListAsync(ct);

        return result;
    }

    public async Task<(Guid conversationId, List<MessageDto> messages)> GetOrCreateConversationAsync(Guid userId, Guid otherUserId, CancellationToken ct = default)
    {
        var conv = await FindConversationAsync(userId, otherUserId, ct);

        if (conv == null)
        {
            // Anti-bypass: no chat before a deal is sealed. A conversation can only
            // be opened once the two parties have an accepted offer between them.
            if (!await HasDealBetweenAsync(userId, otherUserId, ct))
                throw new InvalidOperationException("Messaging unlocks after an offer is accepted.");

            var (u1, u2) = userId.CompareTo(otherUserId) < 0 ? (userId, otherUserId) : (otherUserId, userId);
            conv = new Conversation
            {
                Id = Guid.NewGuid(),
                User1Id = u1,
                User2Id = u2
            };
            _db.Conversations.Add(conv);
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                // Race: another request created the conversation first — find it.
                _db.ChangeTracker.Clear();
                conv = await FindConversationAsync(userId, otherUserId, ct)
                    ?? throw new InvalidOperationException("Failed to create conversation.");
            }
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
            .ToListAsync(ct);

        return (conv.Id, messages);
    }

    public async Task<MessageDto> SendMessageAsync(Guid senderId, Guid recipientId, string content, bool isSystem = false, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(content))
            throw new InvalidOperationException("Message content cannot be empty.");
        if (content.Length > 4000)
            throw new InvalidOperationException("Message content exceeds the 4000-character limit.");
        if (senderId == recipientId)
            throw new InvalidOperationException("Cannot send a message to yourself.");

        var conv = await FindConversationAsync(senderId, recipientId, ct);

        if (conv == null)
        {
            // Anti-bypass: block opening a fresh chat before a deal exists. System
            // messages (platform notifications) are exempt — they're not user contact.
            if (!isSystem && !await HasDealBetweenAsync(senderId, recipientId, ct))
                throw new InvalidOperationException("Messaging unlocks after an offer is accepted.");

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
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException) when (conv.Id != Guid.Empty)
        {
            // Race: another request created the conversation first — retry with existing.
            _db.ChangeTracker.Clear();
            conv = await FindConversationAsync(senderId, recipientId, ct)
                ?? throw new InvalidOperationException("Failed to create conversation.");
            message.ConversationId = conv.Id;
            _db.Messages.Add(message);
            conv.LastMessageAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }

        var sender = await _db.Users.FindAsync(new object[] { senderId }, ct);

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

    public async Task<IMessageService.MarkAsReadResult> MarkAsReadAsync(Guid conversationId, Guid userId, CancellationToken ct = default)
    {
        // D1: validate the caller is actually a participant. Without this,
        // user C could call MarkAsRead on conversation A↔B and the filter
        // `SenderId != C` would match every unread message in that conversation
        // (since C is in neither role), flipping B's unread badge to zero
        // without B ever having seen the message. Low-impact griefing + a
        // conversation-ID enumeration oracle — both closed here.
        var conversation = await _db.Conversations
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == conversationId, ct);
        if (conversation is null)
            return IMessageService.MarkAsReadResult.NotFound;
        if (conversation.User1Id != userId && conversation.User2Id != userId)
            return IMessageService.MarkAsReadResult.Forbidden;

        if (_db.Database.IsRelational())
        {
            await _db.Messages
                .Where(m => m.ConversationId == conversationId && m.SenderId != userId && !m.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsRead, true), ct);
        }
        else
        {
            // InMemory fallback — load-and-mutate.
            var unread = await _db.Messages
                .Where(m => m.ConversationId == conversationId && m.SenderId != userId && !m.IsRead)
                .ToListAsync(ct);
            foreach (var m in unread) m.IsRead = true;
            await _db.SaveChangesAsync(ct);
        }
        return IMessageService.MarkAsReadResult.Ok;
    }

    public async Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct = default)
    {
        return await _db.Messages
            .Where(m => m.SenderId != userId && !m.IsRead &&
                _db.Conversations
                    .Where(c => c.User1Id == userId || c.User2Id == userId)
                    .Select(c => c.Id)
                    .Contains(m.ConversationId))
            .CountAsync(ct);
    }

    public async Task<ApplicationUser?> GetUserAsync(Guid userId, CancellationToken ct = default)
    {
        return await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
    }

    public async Task<bool> IsAdminAsync(Guid userId, CancellationToken ct = default)
    {
        return await (
            from ur in _db.UserRoles
            join r in _db.Roles on ur.RoleId equals r.Id
            where ur.UserId == userId && r.Name == "Admin"
            select ur
        ).AnyAsync(ct);
    }

    private async Task<Conversation?> FindConversationAsync(Guid userId, Guid otherUserId, CancellationToken ct = default)
    {
        return await _db.Conversations.FirstOrDefaultAsync(c =>
            (c.User1Id == userId && c.User2Id == otherUserId) ||
            (c.User1Id == otherUserId && c.User2Id == userId), ct);
    }

    /// <summary>
    /// True when a sealed deal exists between the two users: an Accepted bid by one
    /// on a job posted by the other (the offer-model deal), or — for backward
    /// compatibility — an accepted/completed direct booking between them.
    /// This is the gate that keeps chat off the platform until a match is confirmed.
    /// </summary>
    private async Task<bool> HasDealBetweenAsync(Guid a, Guid b, CancellationToken ct = default)
    {
        var hasAcceptedBid = await (
            from bid in _db.Bids
            join job in _db.JobRequests on bid.JobRequestId equals job.Id
            where bid.Status == BidStatus.Accepted &&
                  ((bid.CraftsmanId == a && job.CustomerId == b) ||
                   (bid.CraftsmanId == b && job.CustomerId == a))
            select bid.Id).AnyAsync(ct);
        if (hasAcceptedBid) return true;

        return await _db.Bookings.AnyAsync(bk =>
            (bk.Status == BookingStatus.Accepted || bk.Status == BookingStatus.Completed) &&
            ((bk.CustomerId == a && bk.CraftsmanId == b) ||
             (bk.CustomerId == b && bk.CraftsmanId == a)), ct);
    }
}
