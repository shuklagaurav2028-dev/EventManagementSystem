using EventManagement.API.DTOs;
using EventManagement.API.Models;

namespace EventManagement.Tests;

public class ReportServiceTests
{
    [Fact]
    public async Task Organiser_report_only_includes_own_events_while_admin_sees_all()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var other = t.AddUser("Other", AppRoles.Organiser);
        var admin = t.AddUser("Root", AppRoles.SuperAdmin);
        t.AddEvent(org);
        t.AddEvent(other);
        t.AddEvent(other);

        Assert.Equal(1, (await t.Reports.GetSummaryAsync(TestContext.ActorOf(org))).TotalEvents);
        Assert.Equal(3, (await t.Reports.GetSummaryAsync(TestContext.ActorOf(admin))).TotalEvents);
        Assert.Null((await t.Reports.GetSummaryAsync(TestContext.ActorOf(org))).TotalUsers);
        Assert.NotNull((await t.Reports.GetSummaryAsync(TestContext.ActorOf(admin))).TotalUsers);
    }

    [Fact]
    public async Task Summary_counts_seats_revenue_waitlist_and_fill_rate()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var ev = t.AddEvent(org, capacity: 4, price: 100);
        for (var i = 0; i < 6; i++)
            await t.Bookings.CreateAsync(new CreateBookingRequest { EventId = ev.Id }, TestContext.ActorOf(t.AddUser($"U{i}")));

        var s = await t.Reports.GetSummaryAsync(TestContext.ActorOf(org));

        Assert.Equal(4, s.ConfirmedSeats);
        Assert.Equal(2, s.WaitlistedBookings);
        Assert.Equal(400m, s.Revenue);
        Assert.Equal(100.0, s.AverageFillRate);
    }

    [Fact]
    public async Task Attendance_csv_lists_participants_and_is_owner_restricted()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var other = t.AddUser("Other", AppRoles.Organiser);
        var p = t.AddUser("Paul");
        var ev = t.AddEvent(org);
        var b = await t.Bookings.CreateAsync(new CreateBookingRequest { EventId = ev.Id }, TestContext.ActorOf(p));
        await t.Bookings.CheckInAsync(b.Value!.Id, TestContext.ActorOf(org));

        var csv = await t.Reports.GetAttendanceCsvAsync(ev.Id, TestContext.ActorOf(org));
        var denied = await t.Reports.GetAttendanceCsvAsync(ev.Id, TestContext.ActorOf(other));

        Assert.True(csv.Succeeded);
        Assert.Contains("Paul", csv.Value);
        Assert.Contains("Yes", csv.Value);
        Assert.False(denied.Succeeded);
    }

    [Fact]
    public async Task Csv_neutralises_formula_injection()
    {
        var t = new TestContext();
        var org = t.AddUser("Olive", AppRoles.Organiser);
        var evil = t.AddUser("=HYPERLINK(\"http://evil\")");
        var ev = t.AddEvent(org);
        await t.Bookings.CreateAsync(new CreateBookingRequest { EventId = ev.Id }, TestContext.ActorOf(evil));

        var csv = await t.Reports.GetAttendanceCsvAsync(ev.Id, TestContext.ActorOf(org));

        Assert.Contains("\"'=HYPERLINK", csv.Value);
    }
}
