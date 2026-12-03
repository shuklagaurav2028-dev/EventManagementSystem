using System.Text;
using EventManagement.API.Common;
using EventManagement.API.Data;
using EventManagement.API.DTOs;
using EventManagement.API.Models;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.API.Services;

public interface IReportService
{
    Task<DashboardSummary> GetSummaryAsync(Actor actor);
    Task<List<EventReportRow>> GetEventReportAsync(Actor actor);
    Task<List<CategoryReportRow>> GetCategoryReportAsync(Actor actor);
    Task<ServiceResult<string>> GetAttendanceCsvAsync(int eventId, Actor actor);
}

public class ReportService : IReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db) => _db = db;

    /// <summary>Super Admin sees everything; an organiser only sees their own events.</summary>
    private IQueryable<Event> Scope(Actor actor) =>
        actor.IsAdmin
            ? _db.Events.AsNoTracking()
            : _db.Events.AsNoTracking().Where(e => e.OrganiserId == actor.UserId);

    public async Task<List<EventReportRow>> GetEventReportAsync(Actor actor)
    {
        var rows = await Scope(actor)
            .OrderByDescending(e => e.StartDate)
            .Select(e => new
            {
                e.Id, e.Title, e.Category, e.StartDate, e.Status, e.Capacity, e.Price,
                Confirmed = e.Bookings.Where(b => b.Status == BookingStatuses.Confirmed).Sum(b => (int?)b.NumberOfTickets) ?? 0,
                Waitlisted = e.Bookings.Count(b => b.Status == BookingStatuses.Waitlisted),
                Cancelled = e.Bookings.Count(b => b.Status == BookingStatuses.Cancelled),
                Attended = e.Bookings.Count(b => b.Attended)
            })
            .ToListAsync();

        return rows.Select(r => new EventReportRow(
            r.Id, r.Title, r.Category, r.StartDate, r.Status, r.Capacity,
            r.Confirmed, r.Waitlisted, r.Cancelled, r.Attended,
            r.Capacity == 0 ? 0 : Math.Round(100.0 * r.Confirmed / r.Capacity, 1),
            r.Confirmed * r.Price)).ToList();
    }

    public async Task<DashboardSummary> GetSummaryAsync(Actor actor)
    {
        var rows = await GetEventReportAsync(actor);
        var live = rows.Where(r => r.Status != EventStatuses.Draft && r.Status != EventStatuses.Cancelled).ToList();

        int? users = null, organisers = null, participants = null;
        if (actor.IsAdmin)
        {
            users = await _db.Users.CountAsync();
            organisers = await _db.Users.CountAsync(u => u.Role == AppRoles.Organiser);
            participants = await _db.Users.CountAsync(u => u.Role == AppRoles.Participant);
        }

        return new DashboardSummary(
            TotalEvents: rows.Count,
            PublishedEvents: rows.Count(r => r.Status == EventStatuses.Published),
            DraftEvents: rows.Count(r => r.Status == EventStatuses.Draft),
            CancelledEvents: rows.Count(r => r.Status == EventStatuses.Cancelled),
            CompletedEvents: rows.Count(r => r.Status == EventStatuses.Completed),
            TotalSeats: live.Sum(r => r.Capacity),
            ConfirmedSeats: rows.Sum(r => r.ConfirmedSeats),
            WaitlistedBookings: rows.Sum(r => r.WaitlistedBookings),
            CancelledBookings: rows.Sum(r => r.CancelledBookings),
            Revenue: rows.Sum(r => r.Revenue),
            AverageFillRate: live.Count == 0 ? 0 : Math.Round(live.Average(r => r.FillRate), 1),
            TotalUsers: users,
            TotalOrganisers: organisers,
            TotalParticipants: participants);
    }

    public async Task<List<CategoryReportRow>> GetCategoryReportAsync(Actor actor)
    {
        var rows = await GetEventReportAsync(actor);
        return rows
            .Where(r => r.Status != EventStatuses.Draft)
            .GroupBy(r => r.Category)
            .Select(g => new CategoryReportRow(g.Key, g.Count(), g.Sum(x => x.ConfirmedSeats), g.Sum(x => x.Revenue)))
            .OrderByDescending(c => c.ConfirmedSeats)
            .ToList();
    }

    public async Task<ServiceResult<string>> GetAttendanceCsvAsync(int eventId, Actor actor)
    {
        var ev = await _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eventId);
        if (ev == null) return ServiceResult<string>.NotFound("Event not found.");
        if (!actor.IsAdmin && ev.OrganiserId != actor.UserId)
            return ServiceResult<string>.Forbidden("You can only export reports of your own events.");

        var bookings = await _db.Bookings.AsNoTracking()
            .Include(b => b.User)
            .Where(b => b.EventId == eventId)
            .OrderBy(b => b.BookingDate)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("BookingId,Participant,Email,Tickets,Status,BookedOn,Attended,CheckInTime");
        foreach (var b in bookings)
        {
            sb.AppendLine(string.Join(",",
                b.Id,
                Csv(b.User!.FullName),
                Csv(b.User.Email),
                b.NumberOfTickets,
                b.Status,
                b.BookingDate.ToString("yyyy-MM-dd HH:mm"),
                b.Attended ? "Yes" : "No",
                b.CheckInTime?.ToString("yyyy-MM-dd HH:mm") ?? ""));
        }
        return ServiceResult<string>.Ok(sb.ToString());
    }

    /// <summary>Quotes a value and neutralises spreadsheet formula injection (=, +, -, @).</summary>
    private static string Csv(string value)
    {
        if (value.Length > 0 && "=+-@".Contains(value[0])) value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
