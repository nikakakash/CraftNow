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
        var senderIdStr = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (senderIdStr is null || !Guid.TryParse(senderIdStr, out var senderId)) return;
        if (!Guid.TryParse(recipientId, out var recipientGuid)) return;

        var message = await _messageService.SendMessageAsync(senderId, recipientGuid, content);

        await Clients.User(recipientId).SendAsync("ReceiveMessage", message);
        await Clients.Caller.SendAsync("ReceiveMessage", message);
    }

    public async Task MarkAsRead(string conversationId)
    {
        var userIdStr = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdStr is null || !Guid.TryParse(userIdStr, out var userId)) return;
        if (!Guid.TryParse(conversationId, out var conversationGuid)) return;

        _ = await _messageService.MarkAsReadAsync(conversationGuid, userId);
    }
}
