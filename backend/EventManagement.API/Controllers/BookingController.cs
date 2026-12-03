using EventManagement.API.Common;
using EventManagement.API.DTOs;
using EventManagement.API.Models;
using EventManagement.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class BookingController : ControllerBase
{
    private readonly IBookingService _bookings;

    public BookingController(IBookingService bookings) => _bookings = bookings;

    /// <summary>Register for an event. The participant is taken from the JWT, never from the request body.</summary>
    [HttpPost]
    public async Task<IActionResult> Create(CreateBookingRequest request) =>
        this.ToActionResult(await _bookings.CreateAsync(request, User.ToActor()!));

    /// <summary>Booking history of the logged-in user.</summary>
    [HttpGet("mine")]
    public async Task<IActionResult> Mine() => Ok(await _bookings.GetMineAsync(User.GetUserId()!.Value));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id) =>
        this.ToActionResult(await _bookings.GetAsync(id, User.ToActor()!));

    [HttpPut("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id) =>
        this.ToActionResult(await _bookings.CancelAsync(id, User.ToActor()!));

    /// <summary>Participants of an event (event owner or Super Admin).</summary>
    [Authorize(Roles = AppRoles.OrganiserOrAdmin)]
    [HttpGet("event/{eventId:int}")]
    public async Task<IActionResult> ForEvent(int eventId) =>
        this.ToActionResult(await _bookings.GetForEventAsync(eventId, User.ToActor()!));

    [Authorize(Roles = AppRoles.OrganiserOrAdmin)]
    [HttpPut("{id:int}/checkin")]
    public async Task<IActionResult> CheckIn(int id) =>
        this.ToActionResult(await _bookings.CheckInAsync(id, User.ToActor()!));
}
