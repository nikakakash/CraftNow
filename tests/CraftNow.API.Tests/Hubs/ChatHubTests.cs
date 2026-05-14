using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using Moq;
using CraftNow.API.Hubs;
using CraftNow.API.Models.DTOs.Messaging;
using CraftNow.API.Services;

namespace CraftNow.API.Tests.Hubs;

public class ChatHubTests
{
    private static (ChatHub hub, Mock<IMessageService> msgs, Mock<IHubCallerClients> clients, Mock<ISingleClientProxy> user, Mock<ISingleClientProxy> caller)
        CreateHub(Guid senderId)
    {
        var msgs = new Mock<IMessageService>();
        var hub = new ChatHub(msgs.Object);

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, senderId.ToString())], "TestAuth");
        var principal = new ClaimsPrincipal(identity);

        var context = new Mock<HubCallerContext>();
        context.Setup(c => c.User).Returns(principal);
        context.Setup(c => c.ConnectionId).Returns("conn-" + senderId);

        var clients = new Mock<IHubCallerClients>();
        var userProxy = new Mock<ISingleClientProxy>();
        var callerProxy = new Mock<ISingleClientProxy>();

        clients.Setup(c => c.User(It.IsAny<string>())).Returns(userProxy.Object);
        clients.Setup(c => c.Caller).Returns(callerProxy.Object);

        hub.Context = context.Object;
        hub.Clients = clients.Object;

        return (hub, msgs, clients, userProxy, callerProxy);
    }

    [Fact]
    public async Task SendMessage_PersistsThenFansOutToRecipientUser_AndEchoesCaller()
    {
        var senderId = Guid.NewGuid();
        var recipientId = Guid.NewGuid();
        var (hub, msgs, clients, userProxy, callerProxy) = CreateHub(senderId);

        var persisted = new MessageDto
        {
            Id = Guid.NewGuid(),
            SenderId = senderId,
            Content = "hi",
            CreatedAt = DateTime.UtcNow
        };
        msgs.Setup(m => m.SendMessageAsync(senderId, recipientId, "hi", false, It.IsAny<CancellationToken>())).ReturnsAsync(persisted);

        await hub.SendMessage(recipientId.ToString(), "hi");

        msgs.Verify(m => m.SendMessageAsync(senderId, recipientId, "hi", false, It.IsAny<CancellationToken>()), Times.Once);
        clients.Verify(c => c.User(recipientId.ToString()), Times.Once);
        userProxy.Verify(p => p.SendCoreAsync("ReceiveMessage", It.IsAny<object[]>(), default), Times.Once);
        callerProxy.Verify(p => p.SendCoreAsync("ReceiveMessage", It.IsAny<object[]>(), default), Times.Once);
    }

    [Fact]
    public async Task SendMessage_WhenUserClaimMissing_DoesNothing()
    {
        var msgs = new Mock<IMessageService>();
        var hub = new ChatHub(msgs.Object);

        var context = new Mock<HubCallerContext>();
        context.Setup(c => c.User).Returns(new ClaimsPrincipal(new ClaimsIdentity()));
        hub.Context = context.Object;

        await hub.SendMessage(Guid.NewGuid().ToString(), "hi");

        msgs.Verify(m => m.SendMessageAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
