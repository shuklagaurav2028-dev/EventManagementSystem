using EventManagement.API.Common;
using EventManagement.API.Data;
using EventManagement.API.Models;
using EventManagement.API.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EventManagement.Tests;

/// <summary>Builds services on top of a fresh in-memory database for every test.</summary>
public class TestContext
{
    public AppDbContext Db { get; }
    public INotificationService Notifier { get; }
    public IWaitlistPromoter Promoter { get; }
    public IEventService Events { get; }
    public IBookingService Bookings { get; }
    public IReportService Reports { get; }

    public TestContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        Db = new AppDbContext(options);
        Notifier = new NotificationService(Db, NullLogger<NotificationService>.Instance);
        Promoter = new WaitlistPromoter(Db, Notifier);
        Events = new EventService(Db, Notifier, Promoter);
        Bookings = new BookingService(Db, Notifier, Promoter);
        Reports = new ReportService(Db);
    }

    public User AddUser(string name, string role = AppRoles.Participant)
    {
        var u = new User { FullName = name, Email = $"{name.ToLower().Replace(' ', '.')}@test.com", Role = role, PasswordHash = "x" };
        Db.Users.Add(u);
        Db.SaveChanges();
        return u;
    }

    public Event AddEvent(User organiser, int capacity = 10, string status = EventStatuses.Published,
        decimal price = 100, DateTime? start = null)
    {
        var s = start ?? DateTime.UtcNow.AddDays(10);
        var e = new Event
        {
            Title = "Test Event", Description = "desc", Category = "Workshop", Location = "Hall",
            StartDate = s, EndDate = s.AddHours(3), Capacity = capacity, Price = price,
            Status = status, OrganiserId = organiser.Id
        };
        Db.Events.Add(e);
        Db.SaveChanges();
        return e;
    }

    public static Actor ActorOf(User u) => new(u.Id, u.Role);
}
