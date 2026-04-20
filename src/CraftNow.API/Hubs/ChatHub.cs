using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using CraftNow.API.Services;

namespace CraftNow.API.Hubs;

/// <summary>
/// Real-time chat hub. Delivery uses SignalR's built-in user-id routing
/// (<c>Clients.User(id)</c>), which fans out across every connection a user has
/// open. Offline recipients receive messages on next login via the persisted
/// conversation; see <see cref="IMessageService.SendMessageAsync"/>.
/// </summary>
[Authorize]
public class ChatHub : Hub
{
    private readonly IMessageService _messageService;

    public ChatHub(IMessageService messageService)
    {
        _messageService = messageService;
    }

    public async Task SendMessage(string recipientId, string content)
    {
        var senderId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (senderId is null) return;

        // Persist first so offline recipients see it on next reconnect.
        var message = await _messageService.SendMessageAsync(
            Guid.Parse(senderId), Guid.Parse(recipientId), content);

        // Fan out to every device the recipient has connected, then echo to sender.
        await Clients.User(recipientId).SendAsync("ReceiveMessage", message);
        await Clients.Caller.SendAsync("ReceiveMessage", message);
    }

    public async Task MarkAsRead(string conversationId)
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId is null) return;

        await _messageService.MarkAsReadAsync(Guid.Parse(conversationId), Guid.Parse(userId));
    }
}
