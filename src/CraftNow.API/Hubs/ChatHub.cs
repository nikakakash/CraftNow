using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using CraftNow.API.Services;

namespace CraftNow.API.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly IMessageService _messageService;
    private static readonly Dictionary<string, string> _userConnections = new(); // userId -> connectionId

    public ChatHub(IMessageService messageService)
    {
        _messageService = messageService;
    }

    public static string? GetConnectionId(string userId)
    {
        lock (_userConnections)
        {
            _userConnections.TryGetValue(userId, out var connectionId);
            return connectionId;
        }
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId != null)
        {
            lock (_userConnections)
            {
                _userConnections[userId] = Context.ConnectionId;
            }
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId != null)
        {
            lock (_userConnections)
            {
                _userConnections.Remove(userId);
            }
        }
        await base.OnDisconnectedAsync(exception);
    }

    public async Task SendMessage(string recipientId, string content)
    {
        var senderId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (senderId == null) return;

        var message = await _messageService.SendMessageAsync(
            Guid.Parse(senderId), Guid.Parse(recipientId), content);

        // Send to recipient if online
        string? recipientConnectionId;
        lock (_userConnections)
        {
            _userConnections.TryGetValue(recipientId, out recipientConnectionId);
        }

        if (recipientConnectionId != null)
        {
            await Clients.Client(recipientConnectionId).SendAsync("ReceiveMessage", message);
        }

        // Also send back to sender for confirmation
        await Clients.Caller.SendAsync("ReceiveMessage", message);
    }

    public async Task MarkAsRead(string conversationId)
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null) return;

        await _messageService.MarkAsReadAsync(Guid.Parse(conversationId), Guid.Parse(userId));
    }
}
