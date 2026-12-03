using EventManagement.API.Data;
using EventManagement.API.DTOs;
using EventManagement.API.Models;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.API.Services;

public interface INotificationService
{
    /// <summary>Queues a notification on the DbContext. The caller is responsible for SaveChanges.</summary>
    void Queue(int userId, string title, string message, string type);
    Task<List<NotificationDto>> GetForUserAsync(int userId);
    Task<int> UnreadCountAsync(int userId);
    Task<bool> MarkReadAsync(int userId, int notificationId);
    Task MarkAllReadAsync(int userId);
}

public class NotificationService : INotificationService
{
    private readonly AppDbContext _db;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(AppDbContext db, ILogger<NotificationService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public void Queue(int userId, string title, string message, string type)
    {
        _db.Notifications.Add(new Notification
        {
            UserId = userId,
            Title = title,
            Message = message,
            Type = type
        });

        // Email delivery is simulated through the log (plug in SendGrid/SMTP here if required).
        _logger.LogInformation("NOTIFY user={UserId} type={Type} title={Title}", userId, type, title);
    }

    public Task<List<NotificationDto>> GetForUserAsync(int userId) =>
        _db.Notifications.AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(100)
            .Select(n => new NotificationDto(n.Id, n.Title, n.Message, n.Type, n.IsRead, n.CreatedAt))
            .ToListAsync();

    public Task<int> UnreadCountAsync(int userId) =>
        _db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);

    public async Task<bool> MarkReadAsync(int userId, int notificationId)
    {
        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == notificationId && x.UserId == userId);
        if (n == null) return false;
        n.IsRead = true;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task MarkAllReadAsync(int userId)
    {
        var unread = await _db.Notifications.Where(n => n.UserId == userId && !n.IsRead).ToListAsync();
        foreach (var n in unread) n.IsRead = true;
        await _db.SaveChangesAsync();
    }
}
