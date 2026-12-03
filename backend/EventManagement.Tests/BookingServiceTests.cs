using EventManagement.API.Common;
using EventManagement.API.DTOs;
using EventManagement.API.Models;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Tests;

public class BookingServiceTests
{
    private static CreateBookingRequest Req(int eventId, int tickets = 1) =>
        new() { EventId = eventId, NumberOfTickets = tickets };

    [Fact]
    public async Task Booking_with_free_seats_is_confirmed()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var p = t.AddUser("Paul");
        var ev = t.AddEvent(org, capacity: 10);

        var result = await t.Bookings.CreateAsync(Req(ev.Id, 2), TestContext.ActorOf(p));

        Assert.Equal(ResultStatus.Created, result.Status);
        Assert.Equal(BookingStatuses.Confirmed, result.Value!.Status);
        Assert.Equal(200m, result.Value.TotalPrice);
    }

    [Fact]
    public async Task Duplicate_active_registration_is_rejected()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var p = t.AddUser("Paul");
        var ev = t.AddEvent(org);

        await t.Bookings.CreateAsync(Req(ev.Id), TestContext.ActorOf(p));
        var second = await t.Bookings.CreateAsync(Req(ev.Id), TestContext.ActorOf(p));

        Assert.Equal(ResultStatus.Conflict, second.Status);
        Assert.Equal(1, await t.Db.Bookings.CountAsync());
    }

    [Fact]
    public async Task User_can_register_again_after_cancelling()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var p = t.AddUser("Paul");
        var ev = t.AddEvent(org);

        var first = await t.Bookings.CreateAsync(Req(ev.Id), TestContext.ActorOf(p));
        await t.Bookings.CancelAsync(first.Value!.Id, TestContext.ActorOf(p));
        var again = await t.Bookings.CreateAsync(Req(ev.Id), TestContext.ActorOf(p));

        Assert.Equal(ResultStatus.Created, again.Status);
    }

    [Fact]
    public async Task Capacity_is_never_exceeded_extra_people_are_waitlisted()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var ev = t.AddEvent(org, capacity: 2);

        var statuses = new List<string>();
        for (var i = 0; i < 4; i++)
        {
            var u = t.AddUser($"User{i}");
            var r = await t.Bookings.CreateAsync(Req(ev.Id), TestContext.ActorOf(u));
            statuses.Add(r.Value!.Status);
        }

        Assert.Equal(2, statuses.Count(s => s == BookingStatuses.Confirmed));
        Assert.Equal(2, statuses.Count(s => s == BookingStatuses.Waitlisted));
    }

    [Fact]
    public async Task Cancelling_a_confirmed_booking_promotes_first_waitlisted_user()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var ev = t.AddEvent(org, capacity: 1);
        var a = t.AddUser("Alice");
        var b = t.AddUser("Bob");
        var c = t.AddUser("Carol");

        var ba = await t.Bookings.CreateAsync(Req(ev.Id), TestContext.ActorOf(a));
        var bb = await t.Bookings.CreateAsync(Req(ev.Id), TestContext.ActorOf(b));
        var bc = await t.Bookings.CreateAsync(Req(ev.Id), TestContext.ActorOf(c));
        Assert.Equal(BookingStatuses.Waitlisted, bb.Value!.Status);

        await t.Bookings.CancelAsync(ba.Value!.Id, TestContext.ActorOf(a));

        var bobNow = await t.Db.Bookings.FindAsync(bb.Value.Id);
        var carolNow = await t.Db.Bookings.FindAsync(bc.Value!.Id);
        Assert.Equal(BookingStatuses.Confirmed, bobNow!.Status);   // first in queue
        Assert.Equal(BookingStatuses.Waitlisted, carolNow!.Status);
        Assert.Contains(await t.Db.Notifications.ToListAsync(), n => n.UserId == b.Id && n.Type == "BookingConfirmation");
    }

    [Fact]
    public async Task Cannot_book_draft_or_started_events()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var p = t.AddUser("Paul");
        var draft = t.AddEvent(org, status: EventStatuses.Draft);
        var started = t.AddEvent(org, start: DateTime.UtcNow.AddHours(-1));

        var r1 = await t.Bookings.CreateAsync(Req(draft.Id), TestContext.ActorOf(p));
        var r2 = await t.Bookings.CreateAsync(Req(started.Id), TestContext.ActorOf(p));

        Assert.Equal(ResultStatus.NotFound, r1.Status);
        Assert.Equal(ResultStatus.BadRequest, r2.Status);
    }

    [Fact]
    public async Task Only_owner_organiser_or_admin_can_cancel()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var otherOrg = t.AddUser("Other", AppRoles.Organiser);
        var admin = t.AddUser("Root", AppRoles.SuperAdmin);
        var owner = t.AddUser("Owner");
        var stranger = t.AddUser("Stranger");
        var ev = t.AddEvent(org);

        var booking = await t.Bookings.CreateAsync(Req(ev.Id), TestContext.ActorOf(owner));
        var id = booking.Value!.Id;

        Assert.Equal(ResultStatus.Forbidden, (await t.Bookings.CancelAsync(id, TestContext.ActorOf(stranger))).Status);
        Assert.Equal(ResultStatus.Forbidden, (await t.Bookings.CancelAsync(id, TestContext.ActorOf(otherOrg))).Status);
        Assert.Equal(ResultStatus.Ok, (await t.Bookings.CancelAsync(id, TestContext.ActorOf(org))).Status);
        Assert.Equal(ResultStatus.Conflict, (await t.Bookings.CancelAsync(id, TestContext.ActorOf(admin))).Status); // already cancelled
    }

    [Fact]
    public async Task Check_in_requires_confirmed_booking_and_owner_organiser()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var other = t.AddUser("Other", AppRoles.Organiser);
        var p = t.AddUser("Paul");
        var ev = t.AddEvent(org);
        var b = await t.Bookings.CreateAsync(Req(ev.Id), TestContext.ActorOf(p));

        Assert.Equal(ResultStatus.Forbidden, (await t.Bookings.CheckInAsync(b.Value!.Id, TestContext.ActorOf(other))).Status);

        var ok = await t.Bookings.CheckInAsync(b.Value.Id, TestContext.ActorOf(org));
        Assert.Equal(ResultStatus.Ok, ok.Status);
        Assert.True(ok.Value!.Attended);

        Assert.Equal(ResultStatus.Conflict, (await t.Bookings.CheckInAsync(b.Value.Id, TestContext.ActorOf(org))).Status);
    }

    [Fact]
    public async Task Participants_see_only_their_own_history()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var a = t.AddUser("Alice");
        var b = t.AddUser("Bob");
        var ev = t.AddEvent(org);
        await t.Bookings.CreateAsync(Req(ev.Id), TestContext.ActorOf(a));
        await t.Bookings.CreateAsync(Req(ev.Id), TestContext.ActorOf(b));

        var mine = await t.Bookings.GetMineAsync(a.Id);

        Assert.Single(mine);
        Assert.Equal(a.Id, mine[0].UserId);
    }
}
