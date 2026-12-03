using EventManagement.API.Common;
using EventManagement.API.Data;
using EventManagement.API.DTOs;
using EventManagement.API.Models;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.API.Services;

public interface IEventService
{
    Task<List<EventDto>> GetEventsAsync(EventQuery query, Actor? actor);
    Task<ServiceResult<EventDto>> GetEventAsync(int id, Actor? actor);
    Task<ServiceResult<EventDto>> CreateAsync(EventRequest request, Actor actor);
    Task<ServiceResult<EventDto>> UpdateAsync(int id, EventRequest request, Actor actor);
    Task<ServiceResult<EventDto>> PublishAsync(int id, Actor actor);
    Task<ServiceResult<EventDto>> CompleteAsync(int id, Actor actor);
    Task<ServiceResult<EventDto>> CancelAsync(int id, Actor actor);
    Task<ServiceResult<bool>> DeleteAsync(int id, Actor actor);
    Task<List<string>> GetCategoriesAsync();
}

public class EventService : IEventService
{
    private readonly AppDbContext _db;
    private readonly INotificationService _notifier;
    private readonly IWaitlistPromoter _promoter;

    public EventService(AppDbContext db, INotificationService notifier, IWaitlistPromoter promoter)
    {
        _db = db;
        _notifier = notifier;
        _promoter = promoter;
    }

    // ---------- projection (computes seat figures in SQL) ----------
    private IQueryable<EventDto> Project(IQueryable<Event> q) =>
        q.Select(e => new EventDto(
            e.Id, e.Title, e.Description, e.Category, e.StartDate, e.EndDate, e.Location,
            e.Capacity, e.Price, e.Status,
            e.Bookings.Where(b => b.Status == BookingStatuses.Confirmed).Sum(b => (int?)b.NumberOfTickets) ?? 0,
            e.Capacity - (e.Bookings.Where(b => b.Status == BookingStatuses.Confirmed).Sum(b => (int?)b.NumberOfTickets) ?? 0),
            e.Bookings.Count(b => b.Status == BookingStatuses.Waitlisted),
            e.OrganiserId,
            e.Organiser != null ? e.Organiser.FullName : null,
            e.CreatedAt));

    /// <summary>Visibility rules: the public sees Published events; organisers also see their own; admins see all.</summary>
    private static IQueryable<Event> ApplyVisibility(IQueryable<Event> q, Actor? actor)
    {
        if (actor == null || actor.Role == AppRoles.Participant)
            return q.Where(e => e.Status == EventStatuses.Published);
        if (actor.IsOrganiser)
            return q.Where(e => e.Status == EventStatuses.Published || e.OrganiserId == actor.UserId);
        return q;
    }

    public async Task<List<EventDto>> GetEventsAsync(EventQuery query, Actor? actor)
    {
        var q = ApplyVisibility(_db.Events.AsNoTracking(), actor);

        if (query.Mine && actor != null && actor.IsOrganiser)
            q = q.Where(e => e.OrganiserId == actor.UserId);
        if (!string.IsNullOrWhiteSpace(query.Category))
            q = q.Where(e => e.Category == query.Category);
        if (!string.IsNullOrWhiteSpace(query.Status))
            q = q.Where(e => e.Status == query.Status);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(e => e.Title.Contains(s) || e.Description.Contains(s) || e.Location.Contains(s));
        }

        return await Project(q.OrderBy(e => e.StartDate)).ToListAsync();
    }

    public async Task<ServiceResult<EventDto>> GetEventAsync(int id, Actor? actor)
    {
        var dto = await Project(ApplyVisibility(_db.Events.AsNoTracking(), actor).Where(e => e.Id == id))
            .FirstOrDefaultAsync();
        return dto == null ? ServiceResult<EventDto>.NotFound("Event not found.") : ServiceResult<EventDto>.Ok(dto);
    }

    public Task<List<string>> GetCategoriesAsync() =>
        _db.Events.AsNoTracking().Where(e => e.Status == EventStatuses.Published)
            .Select(e => e.Category).Distinct().OrderBy(c => c).ToListAsync();

    private async Task<EventDto> LoadDtoAsync(int id) =>
        await Project(_db.Events.AsNoTracking().Where(e => e.Id == id)).FirstAsync();

    /// <summary>Loads an event and checks the caller may manage it (owner organiser or Super Admin).</summary>
    private async Task<(Event? Event, ServiceResult<T>? Error)> LoadManageableAsync<T>(int id, Actor actor)
    {
        var ev = await _db.Events.FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return (null, ServiceResult<T>.NotFound("Event not found."));
        if (!actor.IsAdmin && ev.OrganiserId != actor.UserId)
            return (null, ServiceResult<T>.Forbidden("You can only manage your own events."));
        return (ev, null);
    }

    public async Task<ServiceResult<EventDto>> CreateAsync(EventRequest r, Actor actor)
    {
        if (r.StartDate <= DateTime.UtcNow)
            return ServiceResult<EventDto>.BadRequest("Start date must be in the future.");

        var ev = new Event
        {
            Title = r.Title.Trim(),
            Description = r.Description.Trim(),
            Category = r.Category.Trim(),
            StartDate = r.StartDate,
            EndDate = r.EndDate,
            Location = r.Location.Trim(),
            Capacity = r.Capacity,
            Price = r.Price,
            Status = EventStatuses.Draft,
            OrganiserId = actor.UserId
        };
        _db.Events.Add(ev);
        await _db.SaveChangesAsync();
        return ServiceResult<EventDto>.Created(await LoadDtoAsync(ev.Id));
    }

    public async Task<ServiceResult<EventDto>> UpdateAsync(int id, EventRequest r, Actor actor)
    {
        var (ev, error) = await LoadManageableAsync<EventDto>(id, actor);
        if (error != null) return error;
        ev = ev!;

        if (ev.Status is EventStatuses.Cancelled or EventStatuses.Completed)
            return ServiceResult<EventDto>.Conflict($"A {ev.Status.ToLower()} event cannot be edited.");

        var confirmed = await _db.Bookings
            .Where(b => b.EventId == id && b.Status == BookingStatuses.Confirmed)
            .SumAsync(b => (int?)b.NumberOfTickets) ?? 0;
        if (r.Capacity < confirmed)
            return ServiceResult<EventDto>.BadRequest($"Capacity cannot be lower than the {confirmed} seats already booked.");

        ev.Title = r.Title.Trim();
        ev.Description = r.Description.Trim();
        ev.Category = r.Category.Trim();
        ev.StartDate = r.StartDate;
        ev.EndDate = r.EndDate;
        ev.Location = r.Location.Trim();
        ev.Capacity = r.Capacity;
        ev.Price = r.Price;
        await _db.SaveChangesAsync();

        // More seats may now be available for people waiting.
        if (await _promoter.PromoteAsync(ev) > 0) await _db.SaveChangesAsync();

        // Tell attendees something changed.
        var attendeeIds = await _db.Bookings
            .Where(b => b.EventId == id && b.Status != BookingStatuses.Cancelled)
            .Select(b => b.UserId).Distinct().ToListAsync();
        foreach (var uid in attendeeIds)
            _notifier.Queue(uid, "Event updated", $"Details of '{ev.Title}' were updated. Please re-check date and venue.", "EventUpdate");
        if (attendeeIds.Count > 0) await _db.SaveChangesAsync();

        return ServiceResult<EventDto>.Ok(await LoadDtoAsync(id));
    }

    public async Task<ServiceResult<EventDto>> PublishAsync(int id, Actor actor)
    {
        var (ev, error) = await LoadManageableAsync<EventDto>(id, actor);
        if (error != null) return error;

        if (ev!.Status != EventStatuses.Draft)
            return ServiceResult<EventDto>.Conflict("Only draft events can be published.");
        if (ev.StartDate <= DateTime.UtcNow)
            return ServiceResult<EventDto>.BadRequest("Cannot publish an event whose start date has passed.");

        ev.Status = EventStatuses.Published;
        await _db.SaveChangesAsync();
        return ServiceResult<EventDto>.Ok(await LoadDtoAsync(id));
    }

    public async Task<ServiceResult<EventDto>> CompleteAsync(int id, Actor actor)
    {
        var (ev, error) = await LoadManageableAsync<EventDto>(id, actor);
        if (error != null) return error;

        if (ev!.Status != EventStatuses.Published)
            return ServiceResult<EventDto>.Conflict("Only published events can be marked as completed.");

        ev.Status = EventStatuses.Completed;
        await _db.SaveChangesAsync();
        return ServiceResult<EventDto>.Ok(await LoadDtoAsync(id));
    }

    public async Task<ServiceResult<EventDto>> CancelAsync(int id, Actor actor)
    {
        var (ev, error) = await LoadManageableAsync<EventDto>(id, actor);
        if (error != null) return error;

        if (ev!.Status is EventStatuses.Cancelled or EventStatuses.Completed)
            return ServiceResult<EventDto>.Conflict($"Event is already {ev.Status.ToLower()}.");

        ev.Status = EventStatuses.Cancelled;

        var active = await _db.Bookings
            .Where(b => b.EventId == id && b.Status != BookingStatuses.Cancelled)
            .ToListAsync();
        foreach (var b in active)
        {
            b.Status = BookingStatuses.Cancelled;
            b.CancelledAt = DateTime.UtcNow;
            _notifier.Queue(b.UserId, "Event cancelled",
                $"'{ev.Title}' has been cancelled by the organiser. Your booking was cancelled automatically.",
                "Cancellation");
        }

        await _db.SaveChangesAsync();
        return ServiceResult<EventDto>.Ok(await LoadDtoAsync(id));
    }

    public async Task<ServiceResult<bool>> DeleteAsync(int id, Actor actor)
    {
        var (ev, error) = await LoadManageableAsync<bool>(id, actor);
        if (error != null) return error;

        if (await _db.Bookings.AnyAsync(b => b.EventId == id))
            return ServiceResult<bool>.Conflict("This event has bookings and cannot be deleted. Cancel it instead.");

        _db.Events.Remove(ev!);
        await _db.SaveChangesAsync();
        return ServiceResult<bool>.Ok(true);
    }
}
