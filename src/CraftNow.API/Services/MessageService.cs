using Microsoft.EntityFrameworkCore;
using CraftNow.API.Data;
using CraftNow.API.Models.DTOs.Messaging;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;

namespace CraftNow.API.Services;

public class MessageService : IMessageService
{
    /// <summary>
    /// How much history a conversation open returns. Enough to scroll back through a
    /// normal exchange without pulling years of chat on every click.
    /// </summary>
    private const int MaxMessagesPerConversationLoad = 100;

    /// <summary>Cap on the conversation list. Sorted newest-activity first.</summary>
    private const int MaxConversations = 200;

    private readonly ApplicationDbContext _db;

    public MessageService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<ConversationDto>> GetConversationsAsync(Guid userId, CancellationToken ct = default)
    {
        // M7-style two-query split. The previous single query carried two correlated
        // subqueries per conversation row (last message, unread count); this reduces it
        // to one flat page query plus two batched lookups over just that page's ids.
        var conversations = await _db.Conversations
            .AsNoTracking()
            .Where(c => c.User1Id == userId || c.User2Id == userId)
            .OrderByDescending(c => c.LastMessageAt)
            .Take(MaxConversations)
            .Select(c => new ConversationDto
            {
                Id = c.Id,
                OtherUserId = c.User1Id == userId ? c.User2Id : c.User1Id,
                OtherUserName = c.User1Id == userId ? c.User2.FullName : c.User1.FullName,
                OtherUserPhoto = c.User1Id == userId ? c.User2.ProfilePhotoUrl : c.User1.ProfilePhotoUrl,
                LastMessageAt = c.LastMessageAt,
            })
            .ToListAsync(ct);

        if (conversations.Count == 0) return conversations;

        var ids = conversations.Select(c => c.Id).ToList();

        // Unread counts for every conversation on the page, in one GROUP BY.
        var unreadByConversation = await _db.Messages
            .AsNoTracking()
            .Where(m => ids.Contains(m.ConversationId) && m.SenderId != userId && !m.IsRead)
            .GroupBy(m => m.ConversationId)
            .Select(g => new { ConversationId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ConversationId, x => x.Count, ct);

        // Last message per conversation. Grouping with a nested OrderBy doesn't translate
        // on all providers, so the newest timestamp is resolved first and the rows joined
        // back on (ConversationId, CreatedAt).
        var latestAt = await _db.Messages
            .AsNoTracking()
            .Where(m => ids.Contains(m.ConversationId))
            .GroupBy(m => m.ConversationId)
            .Select(g => new { ConversationId = g.Key, CreatedAt = g.Max(m => m.CreatedAt) })
            .ToListAsync(ct);

        var latestKeys = latestAt.Select(x => x.CreatedAt).ToList();
        var lastMessages = await _db.Messages
            .AsNoTracking()
            .Where(m => ids.Contains(m.ConversationId) && latestKeys.Contains(m.CreatedAt))
            .Select(m => new { m.ConversationId, m.CreatedAt, m.Content })
            .ToListAsync(ct);

        var lastByConversation = latestAt
            .Select(x => new
            {
                x.ConversationId,
                Content = lastMessages
                    .Where(m => m.ConversationId == x.ConversationId && m.CreatedAt == x.CreatedAt)
                    .Select(m => m.Content)
                    .FirstOrDefault()
            })
            .ToDictionary(x => x.ConversationId, x => x.Content);

        foreach (var c in conversations)
        {
            c.UnreadCount = unreadByConversation.TryGetValue(c.Id, out var unread) ? unread : 0;
            c.LastMessage = lastByConversation.TryGetValue(c.Id, out var last) ? last : null;
        }

        return conversations;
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

        // Newest-first + Take, then reversed in memory back to chronological order for
        // the client. Ordering ascending and taking the first N would hand back the
        // OLDEST messages, which is the opposite of what a chat window wants. Long-lived
        // conversations previously loaded their entire history on every open.
        var recent = await _db.Messages
            .AsNoTracking()
            .Where(m => m.ConversationId == conv.Id)
            .OrderByDescending(m => m.CreatedAt)
            .Take(MaxMessagesPerConversationLoad)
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

        recent.Reverse();
        return (conv.Id, recent);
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
