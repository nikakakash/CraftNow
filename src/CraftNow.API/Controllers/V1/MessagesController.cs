using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using CraftNow.API.Hubs;
using CraftNow.API.Models.DTOs.Messaging;
using CraftNow.API.Services;

namespace CraftNow.API.Controllers.V1;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class MessagesController : ControllerBase
{
    private readonly IMessageService _messageService;
    private readonly IHubContext<ChatHub> _hubContext;

    public MessagesController(IMessageService messageService, IHubContext<ChatHub> hubContext)
    {
        _messageService = messageService;
        _hubContext = hubContext;
    }

    [HttpGet("conversations")]
    public async Task<ActionResult<List<ConversationDto>>> GetConversations()
    {
        var userId = GetUserId();
        var conversations = await _messageService.GetConversationsAsync(userId);
        return Ok(conversations);
    }

    [HttpGet("conversations/{otherUserId:guid}")]
    public async Task<ActionResult> GetConversation(Guid otherUserId)
    {
        var userId = GetUserId();
        var (conversationId, messages) = await _messageService.GetOrCreateConversationAsync(userId, otherUserId);
        return Ok(new { conversationId, messages });
    }

    [HttpPost("send")]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("messaging")]
    public async Task<ActionResult<MessageDto>> SendMessage([FromBody] SendMessageRequest request)
    {
        var userId = GetUserId();

        // Block non-admins from messaging admin accounts
        var recipient = await _messageService.GetUserAsync(request.RecipientId);
        if (recipient != null && await _messageService.IsAdminAsync(request.RecipientId) && !User.IsInRole("Admin"))
        {
            return BadRequest(new { error = "Cannot send messages to admin. Please use the contact form." });
        }

        try
        {
            var message = await _messageService.SendMessageAsync(userId, request.RecipientId, request.Content);
            // Fan out to every device the recipient has connected (no-op if they're offline — the message is persisted).
            await _hubContext.Clients.User(request.RecipientId.ToString()).SendAsync("ReceiveMessage", message);
            return Ok(message);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("unread-count")]
    public async Task<ActionResult> GetUnreadCount()
    {
        var userId = GetUserId();
        var count = await _messageService.GetUnreadCountAsync(userId);
        return Ok(new { count });
    }

    [HttpPost("conversations/{conversationId:guid}/read")]
    public async Task<ActionResult> MarkAsRead(Guid conversationId)
    {
        var userId = GetUserId();
        // D1: only participants may mark read. Outsiders get 403 so we don't
        // let callers flip other users' unread state or use this endpoint as
        // a conversation-ID enumeration oracle.
        var result = await _messageService.MarkAsReadAsync(conversationId, userId);
        return result switch
        {
            IMessageService.MarkAsReadResult.Ok => Ok(),
            IMessageService.MarkAsReadResult.NotFound => NotFound(),
            IMessageService.MarkAsReadResult.Forbidden => Forbid(),
            _ => StatusCode(500),
        };
    }

    private Guid GetUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
