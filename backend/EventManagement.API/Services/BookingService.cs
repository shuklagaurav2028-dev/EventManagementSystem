using System.Data;
using EventManagement.API.Common;
using EventManagement.API.Data;
using EventManagement.API.DTOs;
using EventManagement.API.Models;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.API.Services;

public interface IBookingService
{
    Task<ServiceResult<BookingDto>> CreateAsync(CreateBookingRequest request, Actor actor);
    Task<ServiceResult<BookingDto>> CancelAsync(int bookingId, Actor actor);
    Task<ServiceResult<BookingDto>> GetAsync(int bookingId, Actor actor);
    Task<List<BookingDto>> GetMineAsync(int userId);
    Task<ServiceResult<List<BookingDto>>> GetForEventAsync(int eventId, Actor actor);
    Task<ServiceResult<BookingDto>> CheckInAsync(int bookingId, Actor actor);
}

public class BookingService : IBookingService
{
    private readonly AppDbContext _db;
    private readonly INotificationService _notifier;
    private readonly IWaitlistPromoter _promoter;

    public BookingService(AppDbContext db, INotificationService notifier, IWaitlistPromoter promoter)
    {
        _db = db;
        _notifier = notifier;
        _promoter = promoter;
    }

    private static BookingDto ToDto(Booking b) => new(
        b.Id, b.EventId, b.Event!.Title, b.Event.StartDate, b.Event.Location, b.Event.Status,
        b.UserId, b.User!.FullName, b.User.Email,
        b.NumberOfTickets, b.Event.Price * b.NumberOfTickets,
        b.Status, b.BookingDate, b.CancelledAt, b.Attended, b.CheckInTime);

    private IQueryable<Booking> WithDetails() =>
        _db.Bookings.Include(b => b.Event).Include(b => b.User);

    private async Task<BookingDto> LoadDtoAsync(int id) =>
        ToDto(await WithDetails().AsNoTracking().FirstAsync(b => b.Id == id));

    // ------------------------------------------------------------------ create
    public Task<ServiceResult<BookingDto>> CreateAsync(CreateBookingRequest request, Actor actor) =>
        // The retrying execution strategy used for Azure SQL requires user transactions to run inside it.
        _db.Database.CreateExecutionStrategy().ExecuteAsync(() => CreateCoreAsync(request, actor));

    private async Task<ServiceResult<BookingDto>> CreateCoreAsync(CreateBookingRequest request, Actor actor)
    {
        _db.ChangeTracker.Clear(); // a retry must start from a clean slate

        // Serializable transaction => two people cannot grab the last seat at the same time.
        // (The in-memory provider used by unit tests has no transactions, so we only use one on SQL Server.)
        var useTransaction = _db.Database.IsRelational();
        await using var tx = useTransaction
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable)
            : null;

        var ev = await _db.Events.FirstOrDefaultAsync(e => e.Id == request.EventId);
        if (ev == null || ev.Status != EventStatuses.Published)
            return ServiceResult<BookingDto>.NotFound("Event not found or not open for registration.");

        if (ev.StartDate <= DateTime.UtcNow)
            return ServiceResult<BookingDto>.BadRequest("Registration is closed because the event has already started.");

        if (request.NumberOfTickets > ev.Capacity)
            return ServiceResult<BookingDto>.BadRequest($"This event only has {ev.Capacity} seats in total.");

        var alreadyRegistered = await _db.Bookings.AnyAsync(b =>
            b.EventId == ev.Id && b.UserId == actor.UserId && b.Status != BookingStatuses.Cancelled);
        if (alreadyRegistered)
            return ServiceResult<BookingDto>.Conflict("You are already registered for this event.");

        var confirmed = await _db.Bookings
            .Where(b => b.EventId == ev.Id && b.Status == BookingStatuses.Confirmed)
            .SumAsync(b => (int?)b.NumberOfTickets) ?? 0;

        // Seats are only given out directly if nobody is queued ahead of this person.
        var someoneWaiting = await _db.Bookings.AnyAsync(b =>
            b.EventId == ev.Id && b.Status == BookingStatuses.Waitlisted);
        var fits = request.NumberOfTickets <= ev.Capacity - confirmed;

        var booking = new Booking
        {
            EventId = ev.Id,
            UserId = actor.UserId,
            NumberOfTickets = request.NumberOfTickets,
            BookingDate = DateTime.UtcNow,
            Status = fits && !someoneWaiting ? BookingStatuses.Confirmed : BookingStatuses.Waitlisted
        };
        _db.Bookings.Add(booking);

        if (booking.Status == BookingStatuses.Confirmed)
            _notifier.Queue(actor.UserId, "Booking confirmed",
                $"Your {booking.NumberOfTickets} ticket(s) for '{ev.Title}' are confirmed.", "BookingConfirmation");
        else
            _notifier.Queue(actor.UserId, "Added to waitlist",
                $"'{ev.Title}' is full. You are on the waitlist and will be confirmed automatically if a seat frees up.", "Waitlist");

        await _db.SaveChangesAsync();
        if (tx != null) await tx.CommitAsync();

        var dto = await LoadDtoAsync(booking.Id);
        return ServiceResult<BookingDto>.Created(dto);
    }

    // ------------------------------------------------------------------ cancel
    public Task<ServiceResult<BookingDto>> CancelAsync(int bookingId, Actor actor) =>
        _db.Database.CreateExecutionStrategy().ExecuteAsync(() => CancelCoreAsync(bookingId, actor));

    private async Task<ServiceResult<BookingDto>> CancelCoreAsync(int bookingId, Actor actor)
    {
        _db.ChangeTracker.Clear();

        var useTransaction = _db.Database.IsRelational();
        await using var tx = useTransaction
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable)
            : null;

        var booking = await WithDetails().FirstOrDefaultAsync(b => b.Id == bookingId);
        if (booking == null) return ServiceResult<BookingDto>.NotFound("Booking not found.");

        var isOwner = booking.UserId == actor.UserId;
        var isEventOrganiser = actor.IsOrganiser && booking.Event!.OrganiserId == actor.UserId;
        if (!isOwner && !isEventOrganiser && !actor.IsAdmin)
            return ServiceResult<BookingDto>.Forbidden("You can only cancel your own bookings.");

        if (booking.Status == BookingStatuses.Cancelled)
            return ServiceResult<BookingDto>.Conflict("Booking is already cancelled.");

        if (booking.Attended)
            return ServiceResult<BookingDto>.Conflict("An attended booking cannot be cancelled.");

        var wasConfirmed = booking.Status == BookingStatuses.Confirmed;
        booking.Status = BookingStatuses.Cancelled;
        booking.CancelledAt = DateTime.UtcNow;

        _notifier.Queue(booking.UserId, "Booking cancelled",
            isOwner
                ? $"Your booking for '{booking.Event!.Title}' was cancelled."
                : $"Your booking for '{booking.Event!.Title}' was cancelled by the organiser.",
            "Cancellation");

        await _db.SaveChangesAsync();

        if (wasConfirmed && await _promoter.PromoteAsync(booking.Event!) > 0)
            await _db.SaveChangesAsync();

        if (tx != null) await tx.CommitAsync();
        return ServiceResult<BookingDto>.Ok(await LoadDtoAsync(bookingId));
    }

    // ------------------------------------------------------------------ queries
    public async Task<ServiceResult<BookingDto>> GetAsync(int bookingId, Actor actor)
    {
        var booking = await WithDetails().AsNoTracking().FirstOrDefaultAsync(b => b.Id == bookingId);
        if (booking == null) return ServiceResult<BookingDto>.NotFound("Booking not found.");

        var allowed = booking.UserId == actor.UserId || actor.IsAdmin ||
                      (actor.IsOrganiser && booking.Event!.OrganiserId == actor.UserId);
        return allowed ? ServiceResult<BookingDto>.Ok(ToDto(booking)) : ServiceResult<BookingDto>.Forbidden();
    }

    public async Task<List<BookingDto>> GetMineAsync(int userId)
    {
        var bookings = await WithDetails().AsNoTracking()
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.BookingDate)
            .ToListAsync();
        return bookings.Select(ToDto).ToList();
    }

    public async Task<ServiceResult<List<BookingDto>>> GetForEventAsync(int eventId, Actor actor)
    {
        var ev = await _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eventId);
        if (ev == null) return ServiceResult<List<BookingDto>>.NotFound("Event not found.");
        if (!actor.IsAdmin && ev.OrganiserId != actor.UserId)
            return ServiceResult<List<BookingDto>>.Forbidden("You can only view participants of your own events.");

        var bookings = await WithDetails().AsNoTracking()
            .Where(b => b.EventId == eventId)
            .OrderBy(b => b.BookingDate)
            .ToListAsync();
        return ServiceResult<List<BookingDto>>.Ok(bookings.Select(ToDto).ToList());
    }

    // ------------------------------------------------------------------ attendance
    public async Task<ServiceResult<BookingDto>> CheckInAsync(int bookingId, Actor actor)
    {
        var booking = await WithDetails().FirstOrDefaultAsync(b => b.Id == bookingId);
        if (booking == null) return ServiceResult<BookingDto>.NotFound("Booking not found.");

        if (!actor.IsAdmin && booking.Event!.OrganiserId != actor.UserId)
            return ServiceResult<BookingDto>.Forbidden("You can only check in participants of your own events.");

        if (booking.Status != BookingStatuses.Confirmed)
            return ServiceResult<BookingDto>.Conflict("Only confirmed bookings can be checked in.");

        if (booking.Attended)
            return ServiceResult<BookingDto>.Conflict("Participant is already checked in.");

        booking.Attended = true;
        booking.CheckInTime = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return ServiceResult<BookingDto>.Ok(ToDto(booking));
    }
}
