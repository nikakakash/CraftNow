using FluentAssertions;
using CraftNow.API.Data;
using CraftNow.API.Models.Entities;
using CraftNow.API.Models.Enums;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Services;

public class MessageServiceTests
{
    /// <summary>
    /// Seeds a sealed deal (job + accepted bid) so the two users pass the
    /// post-deal messaging gate. Caller still SaveChanges afterwards.
    /// </summary>
    private static void SeedDeal(ApplicationDbContext db, Guid customerId, Guid craftsmanId)
    {
        var job = TestDataSeeder.CreateJobRequest(customerId);
        db.JobRequests.Add(job);
        db.Bids.Add(TestDataSeeder.CreateBid(job.Id, craftsmanId, status: BidStatus.Accepted));
    }

    private static (ApplicationUser user1, ApplicationUser user2) CreateOrderedUsers()
    {
        // Create two users and return them so user1.Id < user2.Id (matches service ordering)
        var idA = Guid.NewGuid();
        var idB = Guid.NewGuid();
        var (smallId, bigId) = idA.CompareTo(idB) < 0 ? (idA, idB) : (idB, idA);

        var user1 = TestDataSeeder.CreateCustomer(id: smallId, firstName: "Alice", lastName: "Smith");
        var user2 = TestDataSeeder.CreateCraftsman(id: bigId, firstName: "Bob", lastName: "Jones");
        return (user1, user2);
    }

    private static Conversation CreateConversation(Guid user1Id, Guid user2Id, Guid? id = null)
    {
        var (u1, u2) = user1Id.CompareTo(user2Id) < 0 ? (user1Id, user2Id) : (user2Id, user1Id);
        return new Conversation
        {
            Id = id ?? Guid.NewGuid(),
            User1Id = u1,
            User2Id = u2,
            LastMessageAt = DateTime.UtcNow
        };
    }

    private static Message CreateMessage(Guid conversationId, Guid senderId, string content = "Hello", bool isRead = false)
    {
        return new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversationId,
            SenderId = senderId,
            Content = content,
            IsRead = isRead,
            CreatedAt = DateTime.UtcNow
        };
    }

    // 1
    [Fact]
    public async Task GetConversationsAsync_NoConversations_ReturnsEmptyList()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var user = TestDataSeeder.CreateCustomer();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        // Act
        var result = await sut.GetConversationsAsync(user.Id);

        // Assert
        result.Should().BeEmpty();
    }

    // 2
    [Fact]
    public async Task GetConversationsAsync_HasConversations_ReturnsAll()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        var user3 = TestDataSeeder.CreateCustomer(firstName: "Charlie", lastName: "Brown");
        db.Users.AddRange(user1, user2, user3);

        var conv1 = CreateConversation(user1.Id, user2.Id);
        var conv2 = CreateConversation(user1.Id, user3.Id);
        db.Conversations.AddRange(conv1, conv2);
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        // Act
        var result = await sut.GetConversationsAsync(user1.Id);

        // Assert
        result.Should().HaveCount(2);
    }

    // 3
    [Fact]
    public async Task GetConversationsAsync_ReturnsCorrectUnreadCount()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        db.Users.AddRange(user1, user2);

        var conv = CreateConversation(user1.Id, user2.Id);
        db.Conversations.Add(conv);

        // 2 unread messages from user2 to user1
        db.Messages.Add(CreateMessage(conv.Id, user2.Id, "msg1", isRead: false));
        db.Messages.Add(CreateMessage(conv.Id, user2.Id, "msg2", isRead: false));
        // 1 read message from user2
        db.Messages.Add(CreateMessage(conv.Id, user2.Id, "msg3", isRead: true));
        // 1 message from user1 (should not count as unread for user1)
        db.Messages.Add(CreateMessage(conv.Id, user1.Id, "msg4", isRead: false));
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        // Act
        var result = await sut.GetConversationsAsync(user1.Id);

        // Assert
        result.Should().ContainSingle();
        result[0].UnreadCount.Should().Be(2);
    }

    // 4
    [Fact]
    public async Task GetConversationsAsync_ReturnsLastMessage()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        db.Users.AddRange(user1, user2);

        var conv = CreateConversation(user1.Id, user2.Id);
        db.Conversations.Add(conv);

        var olderMsg = CreateMessage(conv.Id, user1.Id, "older message");
        olderMsg.CreatedAt = DateTime.UtcNow.AddMinutes(-10);
        var newerMsg = CreateMessage(conv.Id, user2.Id, "newer message");
        newerMsg.CreatedAt = DateTime.UtcNow;
        db.Messages.AddRange(olderMsg, newerMsg);
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        // Act
        var result = await sut.GetConversationsAsync(user1.Id);

        // Assert
        result.Should().ContainSingle();
        result[0].LastMessage.Should().Be("newer message");
    }

    // 5
    [Fact]
    public async Task GetOrCreateConversationAsync_NoExistingConversation_CreatesNew()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        db.Users.AddRange(user1, user2);
        SeedDeal(db, user1.Id, user2.Id);
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        // Act
        var (conversationId, messages) = await sut.GetOrCreateConversationAsync(user1.Id, user2.Id);

        // Assert
        conversationId.Should().NotBeEmpty();
        db.Conversations.Should().ContainSingle();
    }

    // 6
    [Fact]
    public async Task GetOrCreateConversationAsync_ExistingConversation_ReturnsSame()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        db.Users.AddRange(user1, user2);

        var existingConv = CreateConversation(user1.Id, user2.Id);
        db.Conversations.Add(existingConv);
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        // Act
        var (conversationId, _) = await sut.GetOrCreateConversationAsync(user1.Id, user2.Id);

        // Assert
        conversationId.Should().Be(existingConv.Id);
        db.Conversations.Should().ContainSingle();
    }

    // 7
    [Fact]
    public async Task GetOrCreateConversationAsync_ReturnsMessages()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        db.Users.AddRange(user1, user2);

        var conv = CreateConversation(user1.Id, user2.Id);
        db.Conversations.Add(conv);
        db.Messages.Add(CreateMessage(conv.Id, user1.Id, "Hello!"));
        db.Messages.Add(CreateMessage(conv.Id, user2.Id, "Hi there!"));
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        // Act
        var (_, messages) = await sut.GetOrCreateConversationAsync(user1.Id, user2.Id);

        // Assert
        messages.Should().HaveCount(2);
        messages.Select(m => m.Content).Should().Contain("Hello!");
        messages.Select(m => m.Content).Should().Contain("Hi there!");
    }

    // 8
    [Fact]
    public async Task SendMessageAsync_CreatesMessage()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        db.Users.AddRange(user1, user2);

        var conv = CreateConversation(user1.Id, user2.Id);
        db.Conversations.Add(conv);
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        // Act
        var result = await sut.SendMessageAsync(user1.Id, user2.Id, "Test message");

        // Assert
        result.Should().NotBeNull();
        result.Content.Should().Be("Test message");
        result.SenderId.Should().Be(user1.Id);
        db.Messages.Should().ContainSingle();
    }

    // 9
    [Fact]
    public async Task SendMessageAsync_CreatesConversationIfNotExists()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        db.Users.AddRange(user1, user2);
        SeedDeal(db, user1.Id, user2.Id);
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        // Act
        var result = await sut.SendMessageAsync(user1.Id, user2.Id, "First message");

        // Assert
        result.Should().NotBeNull();
        result.Content.Should().Be("First message");
        db.Conversations.Should().ContainSingle();
        db.Messages.Should().ContainSingle();
    }

    // 10
    [Fact]
    public async Task SendMessageAsync_UpdatesLastMessageAt()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        db.Users.AddRange(user1, user2);

        var conv = CreateConversation(user1.Id, user2.Id);
        conv.LastMessageAt = DateTime.UtcNow.AddHours(-1);
        db.Conversations.Add(conv);
        await db.SaveChangesAsync();
        var beforeSend = DateTime.UtcNow;
        var sut = new MessageService(db);

        // Act
        await sut.SendMessageAsync(user1.Id, user2.Id, "New message");

        // Assert
        var updatedConv = db.Conversations.First();
        updatedConv.LastMessageAt.Should().BeOnOrAfter(beforeSend);
    }

    // 11 - MarkAsReadAsync now uses IsRelational() fallback so it works on InMemory.
    [Fact]
    public async Task MarkAsReadAsync_MarksMessagesAsRead()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        db.Users.AddRange(user1, user2);

        var conv = CreateConversation(user1.Id, user2.Id);
        db.Conversations.Add(conv);
        db.Messages.Add(CreateMessage(conv.Id, user2.Id, "unread", isRead: false));
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        // Act
        var result = await sut.MarkAsReadAsync(conv.Id, user1.Id);

        // Assert
        result.Should().Be(IMessageService.MarkAsReadResult.Ok);
        db.Messages.Single().IsRead.Should().BeTrue();
    }

    // 12
    [Fact]
    public async Task MarkAsReadAsync_OnlyMarksOtherUsersMessages()
    {
        // The method filters by SenderId != userId, meaning only the OTHER user's messages get marked.
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        db.Users.AddRange(user1, user2);

        var conv = CreateConversation(user1.Id, user2.Id);
        db.Conversations.Add(conv);

        // user1's own message should NOT be marked as read
        db.Messages.Add(CreateMessage(conv.Id, user1.Id, "my msg", isRead: false));
        // user2's message SHOULD be marked as read
        db.Messages.Add(CreateMessage(conv.Id, user2.Id, "their msg", isRead: false));
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        // Act
        var result = await sut.MarkAsReadAsync(conv.Id, user1.Id);

        // Assert
        result.Should().Be(IMessageService.MarkAsReadResult.Ok);
        var msgs = db.Messages.ToList();
        msgs.Single(m => m.SenderId == user1.Id).IsRead.Should().BeFalse("own messages stay unread");
        msgs.Single(m => m.SenderId == user2.Id).IsRead.Should().BeTrue("other's messages get marked read");
    }

    // D1: the interesting paths — non-participant and nonexistent conversation —
    // both short-circuit BEFORE ExecuteUpdateAsync, so they work on InMemory.
    [Fact]
    public async Task MarkAsReadAsync_NotAParticipant_ReturnsForbiddenAndDoesNotWrite()
    {
        // Arrange: user1 + user2 chat; outsider tries to mark it read.
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        var outsider = TestDataSeeder.CreateCustomer(firstName: "Mallory", lastName: "Outsider");
        db.Users.AddRange(user1, user2, outsider);

        var conv = CreateConversation(user1.Id, user2.Id);
        db.Conversations.Add(conv);
        db.Messages.Add(CreateMessage(conv.Id, user1.Id, "private", isRead: false));
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        // Act
        var result = await sut.MarkAsReadAsync(conv.Id, outsider.Id);

        // Assert
        result.Should().Be(IMessageService.MarkAsReadResult.Forbidden);
        // The message stays unread — the early return prevents the write.
        var message = db.Messages.Single();
        message.IsRead.Should().BeFalse();
    }

    [Fact]
    public async Task MarkAsReadAsync_NonexistentConversation_ReturnsNotFound()
    {
        // D1: guard returns NotFound before reaching ExecuteUpdateAsync, so
        // this works cleanly on InMemory and documents the 404 path.
        using var db = TestDbContextFactory.Create();
        var user = TestDataSeeder.CreateCustomer();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        // Act
        var result = await sut.MarkAsReadAsync(Guid.NewGuid(), user.Id);

        // Assert
        result.Should().Be(IMessageService.MarkAsReadResult.NotFound);
    }

    // 13
    [Fact]
    public async Task GetUnreadCountAsync_NoUnread_ReturnsZero()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        db.Users.AddRange(user1, user2);

        var conv = CreateConversation(user1.Id, user2.Id);
        db.Conversations.Add(conv);
        // All messages from user2 are read
        db.Messages.Add(CreateMessage(conv.Id, user2.Id, "read msg", isRead: true));
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        // Act
        var result = await sut.GetUnreadCountAsync(user1.Id);

        // Assert
        result.Should().Be(0);
    }

    // 14
    [Fact]
    public async Task GetUnreadCountAsync_WithUnread_ReturnsCorrectCount()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        db.Users.AddRange(user1, user2);

        var conv = CreateConversation(user1.Id, user2.Id);
        db.Conversations.Add(conv);
        db.Messages.Add(CreateMessage(conv.Id, user2.Id, "unread1", isRead: false));
        db.Messages.Add(CreateMessage(conv.Id, user2.Id, "unread2", isRead: false));
        db.Messages.Add(CreateMessage(conv.Id, user2.Id, "read", isRead: true));
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        // Act
        var result = await sut.GetUnreadCountAsync(user1.Id);

        // Assert
        result.Should().Be(2);
    }

    // 15
    [Fact]
    public async Task GetUnreadCountAsync_OnlyCountsMessagesNotFromUser()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        db.Users.AddRange(user1, user2);

        var conv = CreateConversation(user1.Id, user2.Id);
        db.Conversations.Add(conv);
        // user1's own unread messages should NOT be counted
        db.Messages.Add(CreateMessage(conv.Id, user1.Id, "my own unread", isRead: false));
        // user2's unread message SHOULD be counted
        db.Messages.Add(CreateMessage(conv.Id, user2.Id, "their unread", isRead: false));
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        // Act
        var result = await sut.GetUnreadCountAsync(user1.Id);

        // Assert
        result.Should().Be(1);
    }

    // ===== Content validation (Phase 2A) =====

    [Fact]
    public async Task SendMessageAsync_EmptyContent_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        db.Users.AddRange(user1, user2);
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        var act = () => sut.SendMessageAsync(user1.Id, user2.Id, "   ");
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*empty*");
    }

    [Fact]
    public async Task SendMessageAsync_Over4000Chars_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        db.Users.AddRange(user1, user2);
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        var longContent = new string('A', 4001);
        var act = () => sut.SendMessageAsync(user1.Id, user2.Id, longContent);
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*4000*");
    }

    [Fact]
    public async Task SendMessageAsync_Exactly4000Chars_Succeeds()
    {
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        db.Users.AddRange(user1, user2);
        SeedDeal(db, user1.Id, user2.Id);
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        var content = new string('A', 4000);
        var result = await sut.SendMessageAsync(user1.Id, user2.Id, content);
        result.Content.Should().HaveLength(4000);
    }

    [Fact]
    public async Task SendMessageAsync_SelfMessage_Throws()
    {
        using var db = TestDbContextFactory.Create();
        var user = TestDataSeeder.CreateCustomer();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        var act = () => sut.SendMessageAsync(user.Id, user.Id, "hello");
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*yourself*");
    }

    [Fact]
    public async Task GetOrCreateConversationAsync_LongHistory_ReturnsOnlyMostRecent100()
    {
        // Opening a chat used to load its entire history every time.
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        db.Users.AddRange(user1, user2);

        var conv = CreateConversation(user1.Id, user2.Id);
        db.Conversations.Add(conv);

        var start = DateTime.UtcNow.AddDays(-1);
        for (var i = 0; i < 150; i++)
        {
            var msg = CreateMessage(conv.Id, user1.Id, $"message {i}");
            msg.CreatedAt = start.AddMinutes(i);
            db.Messages.Add(msg);
        }
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        var (_, messages) = await sut.GetOrCreateConversationAsync(user1.Id, user2.Id);

        messages.Should().HaveCount(100);
        // The NEWEST 100, not the oldest — ordering ascending and taking the first N
        // would hand back the start of the conversation, which is the wrong end.
        messages.First().Content.Should().Be("message 50");
        messages.Last().Content.Should().Be("message 149");
    }

    [Fact]
    public async Task GetOrCreateConversationAsync_ReturnsMessagesInChronologicalOrder()
    {
        // The query fetches newest-first then reverses; a regression there would render
        // the chat backwards.
        using var db = TestDbContextFactory.Create();
        var (user1, user2) = CreateOrderedUsers();
        db.Users.AddRange(user1, user2);

        var conv = CreateConversation(user1.Id, user2.Id);
        db.Conversations.Add(conv);

        var first = CreateMessage(conv.Id, user1.Id, "first");
        first.CreatedAt = DateTime.UtcNow.AddMinutes(-10);
        var second = CreateMessage(conv.Id, user2.Id, "second");
        second.CreatedAt = DateTime.UtcNow.AddMinutes(-5);
        var third = CreateMessage(conv.Id, user1.Id, "third");
        third.CreatedAt = DateTime.UtcNow;
        db.Messages.AddRange(third, first, second);
        await db.SaveChangesAsync();
        var sut = new MessageService(db);

        var (_, messages) = await sut.GetOrCreateConversationAsync(user1.Id, user2.Id);

        messages.Select(m => m.Content).Should().ContainInOrder("first", "second", "third");
    }
}
