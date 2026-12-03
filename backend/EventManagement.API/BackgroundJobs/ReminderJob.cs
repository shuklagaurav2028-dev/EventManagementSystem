using EventManagement.API.Data;
using EventManagement.API.Models;
using EventManagement.API.Services;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.API.BackgroundJobs;

/// <summary>
/// Runs every hour and sends a reminder to every confirmed participant whose event starts within 24 hours.
/// </summary>
public class ReminderJob : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<ReminderJob> _logger;

    public ReminderJob(IServiceScopeFactory scopes, ILogger<ReminderJob> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // small delay so the app (and migrations) are fully started first
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SendRemindersAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Reminder job failed");
            }

            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }

    public async Task<int> SendRemindersAsync(CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var notifier = scope.ServiceProvider.GetRequiredService<INotificationService>();

        var now = DateTime.UtcNow;
        var limit = now.AddHours(24);

        var due = await db.Bookings
            .Include(b => b.Event)
            .Where(b => b.Status == BookingStatuses.Confirmed && !b.ReminderSent
                        && b.Event!.Status == EventStatuses.Published
                        && b.Event.StartDate > now && b.Event.StartDate <= limit)
            .ToListAsync(ct);

        foreach (var b in due)
        {
            notifier.Queue(b.UserId, "Event reminder",
                $"'{b.Event!.Title}' starts at {b.Event.StartDate:dd MMM yyyy HH:mm} at {b.Event.Location}.", "Reminder");
            b.ReminderSent = true;
        }

        if (due.Count > 0)
        {
            await db.SaveChangesAsync(ct);
            _logger.LogInformation("Sent {Count} event reminders", due.Count);
        }
        return due.Count;
    }
}
