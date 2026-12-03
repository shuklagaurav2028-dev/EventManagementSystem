using EventManagement.API.Data;
using EventManagement.API.Models;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.API.Services;

public interface IWaitlistPromoter
{
    /// <summary>Moves waitlisted bookings to Confirmed (first come, first served) while seats are free. Caller saves.</summary>
    Task<int> PromoteAsync(Event ev);
}

public class WaitlistPromoter : IWaitlistPromoter
{
    private readonly AppDbContext _db;
    private readonly INotificationService _notifier;

    public WaitlistPromoter(AppDbContext db, INotificationService notifier)
    {
        _db = db;
        _notifier = notifier;
    }

    public async Task<int> PromoteAsync(Event ev)
    {
        if (ev.Status != EventStatuses.Published) return 0;

        var confirmed = await _db.Bookings
            .Where(b => b.EventId == ev.Id && b.Status == BookingStatuses.Confirmed)
            .SumAsync(b => (int?)b.NumberOfTickets) ?? 0;

        var free = ev.Capacity - confirmed;
        if (free <= 0) return 0;

        var waiting = await _db.Bookings
            .Where(b => b.EventId == ev.Id && b.Status == BookingStatuses.Waitlisted)
            .OrderBy(b => b.BookingDate).ThenBy(b => b.Id)
            .ToListAsync();

        var promoted = 0;
        foreach (var booking in waiting)
        {
            if (booking.NumberOfTickets > free) break; // strict first-come-first-served

            booking.Status = BookingStatuses.Confirmed;
            free -= booking.NumberOfTickets;
            promoted++;

            _notifier.Queue(booking.UserId, "You're in! Seat confirmed",
                $"A seat opened up and your waitlisted booking for '{ev.Title}' is now confirmed.",
                "BookingConfirmation");
        }
        return promoted;
    }
}
