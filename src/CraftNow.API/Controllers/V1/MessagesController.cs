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

            // Push real-time via SignalR to recipient
            var recipientConnectionId = ChatHub.GetConnectionId(request.RecipientId.ToString());
            if (recipientConnectionId != null)
            {
                await _hubContext.Clients.Client(recipientConnectionId).SendAsync("ReceiveMessage", message);
            }

            return Ok(message);
        }
        catch (Exception ex)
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
        await _messageService.MarkAsReadAsync(conversationId, userId);
        return Ok();
    }

    private Guid GetUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
