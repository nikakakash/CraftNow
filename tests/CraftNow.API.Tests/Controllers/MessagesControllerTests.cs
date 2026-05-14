using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Moq;
using CraftNow.API.Controllers.V1;
using CraftNow.API.Hubs;
using CraftNow.API.Models.DTOs.Messaging;
using CraftNow.API.Services;
using CraftNow.API.Tests.Helpers;

namespace CraftNow.API.Tests.Controllers;

public class MessagesControllerTests
{
    private readonly Mock<IMessageService> _messageService;
    private readonly Mock<IHubContext<ChatHub>> _hubContext;
    private readonly MessagesController _controller;
    private readonly Guid _userId = Guid.NewGuid();

    public MessagesControllerTests()
    {
        _messageService = new Mock<IMessageService>();
        _hubContext = new Mock<IHubContext<ChatHub>>();

        var mockClients = new Mock<IHubClients>();
        var mockClient = new Mock<ISingleClientProxy>();
        mockClients.Setup(c => c.Client(It.IsAny<string>())).Returns(mockClient.Object);
        mockClients.Setup(c => c.User(It.IsAny<string>())).Returns(mockClient.Object);
        _hubContext.Setup(h => h.Clients).Returns(mockClients.Object);

        _controller = new MessagesController(_messageService.Object, _hubContext.Object);
        ControllerTestHelper.SetUserClaims(_controller, _userId);
    }

    [Fact]
    public async Task GetConversations_ReturnsOkWithList()
    {
        // Arrange
        var conversations = new List<ConversationDto>
        {
            new() { Id = Guid.NewGuid(), OtherUserId = Guid.NewGuid(), OtherUserName = "John", LastMessage = "Hi", UnreadCount = 1 },
            new() { Id = Guid.NewGuid(), OtherUserId = Guid.NewGuid(), OtherUserName = "Jane", LastMessage = "Hello", UnreadCount = 0 }
        };
        _messageService.Setup(s => s.GetConversationsAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(conversations);

        // Act
        var result = await _controller.GetConversations();

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var returned = okResult.Value.Should().BeAssignableTo<List<ConversationDto>>().Subject;
        returned.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetConversation_ReturnsOkWithConversationAndMessages()
    {
        // Arrange
        var otherUserId = Guid.NewGuid();
        var conversationId = Guid.NewGuid();
        var messages = new List<MessageDto>
        {
            new() { Id = Guid.NewGuid(), SenderId = _userId, SenderName = "Me", Content = "Hello", CreatedAt = DateTime.UtcNow }
        };
        _messageService.Setup(s => s.GetOrCreateConversationAsync(_userId, otherUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((conversationId, messages));

        // Act
        var result = await _controller.GetConversation(otherUserId);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task SendMessage_Success_ReturnsOkWithMessage()
    {
        // Arrange
        var recipientId = Guid.NewGuid();
        var request = new SendMessageRequest { RecipientId = recipientId, Content = "Hello there" };
        var messageDto = new MessageDto
        {
            Id = Guid.NewGuid(), SenderId = _userId, SenderName = "Test User",
            Content = "Hello there", CreatedAt = DateTime.UtcNow
        };
        _messageService.Setup(s => s.SendMessageAsync(_userId, recipientId, "Hello there", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(messageDto);

        // Act
        var result = await _controller.SendMessage(request);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var returned = okResult.Value.Should().BeOfType<MessageDto>().Subject;
        returned.Content.Should().Be("Hello there");
    }

    [Fact]
    public async Task SendMessage_Error_ReturnsBadRequest()
    {
        // Arrange
        var request = new SendMessageRequest { RecipientId = Guid.NewGuid(), Content = "Hi" };
        _messageService.Setup(s => s.SendMessageAsync(_userId, request.RecipientId, request.Content, false, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Recipient not found"));

        // Act
        var result = await _controller.SendMessage(request);

        // Assert
        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task GetUnreadCount_ReturnsOkWithCount()
    {
        // Arrange
        _messageService.Setup(s => s.GetUnreadCountAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(5);

        // Act
        var result = await _controller.GetUnreadCount();

        // Assert
        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task MarkAsRead_Participant_ReturnsOk()
    {
        // Arrange
        var conversationId = Guid.NewGuid();
        _messageService.Setup(s => s.MarkAsReadAsync(conversationId, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(IMessageService.MarkAsReadResult.Ok);

        // Act
        var result = await _controller.MarkAsRead(conversationId);

        // Assert
        result.Should().BeOfType<OkResult>();
        _messageService.Verify(s => s.MarkAsReadAsync(conversationId, _userId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task MarkAsRead_NotAParticipant_Returns403()
    {
        // D1: the controller translates the service's Forbidden enum into
        // HTTP 403. ForbidResult is the framework's representation; ASP.NET
        // emits 403 when the user is authenticated (which they are — see
        // the [Authorize] on the controller + SetUserClaims in this fixture).
        var conversationId = Guid.NewGuid();
        _messageService.Setup(s => s.MarkAsReadAsync(conversationId, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(IMessageService.MarkAsReadResult.Forbidden);

        var result = await _controller.MarkAsRead(conversationId);

        result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task MarkAsRead_NonexistentConversation_Returns404()
    {
        // D1: NotFound for unknown IDs rather than silently succeeding.
        var conversationId = Guid.NewGuid();
        _messageService.Setup(s => s.MarkAsReadAsync(conversationId, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(IMessageService.MarkAsReadResult.NotFound);

        var result = await _controller.MarkAsRead(conversationId);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task SendMessage_UsesUserIdFromClaims()
    {
        // Arrange
        var recipientId = Guid.NewGuid();
        var request = new SendMessageRequest { RecipientId = recipientId, Content = "Test" };
        var messageDto = new MessageDto { Id = Guid.NewGuid(), SenderId = _userId, Content = "Test", CreatedAt = DateTime.UtcNow };
        _messageService.Setup(s => s.SendMessageAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(messageDto);

        // Act
        await _controller.SendMessage(request);

        // Assert
        _messageService.Verify(s => s.SendMessageAsync(_userId, recipientId, "Test", false, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetConversations_UsesUserIdFromClaims()
    {
        // Arrange
        _messageService.Setup(s => s.GetConversationsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ConversationDto>());

        // Act
        await _controller.GetConversations();

        // Assert
        _messageService.Verify(s => s.GetConversationsAsync(_userId, It.IsAny<CancellationToken>()), Times.Once);
    }
}
