using EventManagement.API.Common;
using EventManagement.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class NotificationController : ControllerBase
{
    private readonly INotificationService _notifications;

    public NotificationController(INotificationService notifications) => _notifications = notifications;

    [HttpGet]
    public async Task<IActionResult> Get() => Ok(await _notifications.GetForUserAsync(User.GetUserId()!.Value));

    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCount() =>
        Ok(new { count = await _notifications.UnreadCountAsync(User.GetUserId()!.Value) });

    [HttpPut("{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id) =>
        await _notifications.MarkReadAsync(User.GetUserId()!.Value, id) ? NoContent() : NotFound();

    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllRead()
    {
        await _notifications.MarkAllReadAsync(User.GetUserId()!.Value);
        return NoContent();
    }
}
