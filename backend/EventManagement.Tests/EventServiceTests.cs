using EventManagement.API.Common;
using EventManagement.API.DTOs;
using EventManagement.API.Models;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Tests;

public class EventServiceTests
{
    private static EventRequest NewRequest(int capacity = 50) => new()
    {
        Title = "Azure Bootcamp", Description = "Deploy to Azure", Category = "Workshop",
        StartDate = DateTime.UtcNow.AddDays(5), EndDate = DateTime.UtcNow.AddDays(5).AddHours(4),
        Location = "Lab 1", Capacity = capacity, Price = 250
    };

    [Fact]
    public async Task New_events_start_as_draft_and_are_owned_by_creator()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);

        var result = await t.Events.CreateAsync(NewRequest(), TestContext.ActorOf(org));

        Assert.Equal(ResultStatus.Created, result.Status);
        Assert.Equal(EventStatuses.Draft, result.Value!.Status);
        Assert.Equal(org.Id, result.Value.OrganiserId);
    }

    [Fact]
    public async Task Create_in_the_past_is_rejected()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var req = NewRequest();
        req.StartDate = DateTime.UtcNow.AddDays(-1);
        req.EndDate = DateTime.UtcNow.AddDays(-1).AddHours(2);

        var result = await t.Events.CreateAsync(req, TestContext.ActorOf(org));

        Assert.Equal(ResultStatus.BadRequest, result.Status);
    }

    [Fact]
    public async Task Drafts_are_hidden_from_public_and_other_organisers_but_visible_to_owner_and_admin()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var other = t.AddUser("Other", AppRoles.Organiser);
        var admin = t.AddUser("Root", AppRoles.SuperAdmin);
        var draft = t.AddEvent(org, status: EventStatuses.Draft);
        t.AddEvent(org, status: EventStatuses.Published);

        Assert.Single(await t.Events.GetEventsAsync(new EventQuery(), null));
        Assert.Single(await t.Events.GetEventsAsync(new EventQuery(), TestContext.ActorOf(other)));
        Assert.Equal(2, (await t.Events.GetEventsAsync(new EventQuery(), TestContext.ActorOf(org))).Count);
        Assert.Equal(2, (await t.Events.GetEventsAsync(new EventQuery(), TestContext.ActorOf(admin))).Count);
        Assert.Equal(ResultStatus.NotFound, (await t.Events.GetEventAsync(draft.Id, null)).Status);
    }

    [Fact]
    public async Task Organiser_cannot_edit_or_publish_someone_elses_event()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var other = t.AddUser("Other", AppRoles.Organiser);
        var ev = t.AddEvent(org, status: EventStatuses.Draft);

        Assert.Equal(ResultStatus.Forbidden, (await t.Events.UpdateAsync(ev.Id, NewRequest(), TestContext.ActorOf(other))).Status);
        Assert.Equal(ResultStatus.Forbidden, (await t.Events.PublishAsync(ev.Id, TestContext.ActorOf(other))).Status);
    }

    [Fact]
    public async Task Publish_moves_draft_to_published_only_once()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var ev = t.AddEvent(org, status: EventStatuses.Draft);

        var first = await t.Events.PublishAsync(ev.Id, TestContext.ActorOf(org));
        var second = await t.Events.PublishAsync(ev.Id, TestContext.ActorOf(org));

        Assert.Equal(EventStatuses.Published, first.Value!.Status);
        Assert.Equal(ResultStatus.Conflict, second.Status);
    }

    [Fact]
    public async Task Capacity_cannot_drop_below_booked_seats()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var p = t.AddUser("Paul");
        var ev = t.AddEvent(org, capacity: 10);
        await t.Bookings.CreateAsync(new CreateBookingRequest { EventId = ev.Id, NumberOfTickets = 4 }, TestContext.ActorOf(p));

        var tooSmall = await t.Events.UpdateAsync(ev.Id, NewRequest(capacity: 3), TestContext.ActorOf(org));
        var fine = await t.Events.UpdateAsync(ev.Id, NewRequest(capacity: 4), TestContext.ActorOf(org));

        Assert.Equal(ResultStatus.BadRequest, tooSmall.Status);
        Assert.Equal(ResultStatus.Ok, fine.Status);
    }

    [Fact]
    public async Task Increasing_capacity_promotes_waitlisted_users()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var a = t.AddUser("Alice");
        var b = t.AddUser("Bob");
        var ev = t.AddEvent(org, capacity: 1);
        await t.Bookings.CreateAsync(new CreateBookingRequest { EventId = ev.Id }, TestContext.ActorOf(a));
        var waiting = await t.Bookings.CreateAsync(new CreateBookingRequest { EventId = ev.Id }, TestContext.ActorOf(b));
        Assert.Equal(BookingStatuses.Waitlisted, waiting.Value!.Status);

        await t.Events.UpdateAsync(ev.Id, NewRequest(capacity: 2), TestContext.ActorOf(org));

        Assert.Equal(BookingStatuses.Confirmed, (await t.Db.Bookings.FindAsync(waiting.Value.Id))!.Status);
    }

    [Fact]
    public async Task Cancelling_an_event_cancels_all_bookings_and_notifies_participants()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var p = t.AddUser("Paul");
        var ev = t.AddEvent(org);
        await t.Bookings.CreateAsync(new CreateBookingRequest { EventId = ev.Id }, TestContext.ActorOf(p));

        var result = await t.Events.CancelAsync(ev.Id, TestContext.ActorOf(org));

        Assert.Equal(EventStatuses.Cancelled, result.Value!.Status);
        Assert.All(await t.Db.Bookings.ToListAsync(), b => Assert.Equal(BookingStatuses.Cancelled, b.Status));
        Assert.Contains(await t.Db.Notifications.ToListAsync(), n => n.UserId == p.Id && n.Type == "Cancellation");
    }

    [Fact]
    public async Task Events_with_bookings_cannot_be_deleted()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var p = t.AddUser("Paul");
        var withBookings = t.AddEvent(org);
        var empty = t.AddEvent(org);
        await t.Bookings.CreateAsync(new CreateBookingRequest { EventId = withBookings.Id }, TestContext.ActorOf(p));

        Assert.Equal(ResultStatus.Conflict, (await t.Events.DeleteAsync(withBookings.Id, TestContext.ActorOf(org))).Status);
        Assert.Equal(ResultStatus.Ok, (await t.Events.DeleteAsync(empty.Id, TestContext.ActorOf(org))).Status);
    }

    [Fact]
    public async Task Seat_counts_are_reported_correctly()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var ev = t.AddEvent(org, capacity: 3);
        for (var i = 0; i < 5; i++)
            await t.Bookings.CreateAsync(new CreateBookingRequest { EventId = ev.Id }, TestContext.ActorOf(t.AddUser($"U{i}")));

        var dto = (await t.Events.GetEventAsync(ev.Id, null)).Value!;

        Assert.Equal(3, dto.BookedSeats);
        Assert.Equal(0, dto.AvailableSeats);
        Assert.Equal(2, dto.WaitlistCount);
    }
}
