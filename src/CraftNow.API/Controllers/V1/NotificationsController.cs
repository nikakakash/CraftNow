using System.Security.Claims;
using CraftNow.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CraftNow.API.Controllers.V1;

[ApiController]
[Authorize]
[Route("api/v1/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notifications;

    public NotificationsController(INotificationService notifications)
    {
        _notifications = notifications;
    }

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException());

    [HttpGet]
    public async Task<ActionResult<object>> List([FromQuery] int take = 50)
    {
        var rows = await _notifications.GetForUserAsync(CurrentUserId, take);
        return Ok(rows.Select(n => new
        {
            id = n.Id,
            type = n.Type,
            title = n.Title,
            body = n.Body,
            link = n.Link,
            isRead = n.IsRead,
            createdAt = n.CreatedAt
        }));
    }

    [HttpGet("unread-count")]
    public async Task<ActionResult<object>> UnreadCount()
    {
        var count = await _notifications.GetUnreadCountAsync(CurrentUserId);
        return Ok(new { count });
    }

    [HttpPost("{id:guid}/read")]
    public async Task<ActionResult> MarkRead(Guid id)
    {
        await _notifications.MarkReadAsync(CurrentUserId, id);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<ActionResult> MarkAllRead()
    {
        await _notifications.MarkAllReadAsync(CurrentUserId);
        return NoContent();
    }
}
