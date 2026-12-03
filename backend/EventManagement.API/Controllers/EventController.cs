using EventManagement.API.Common;
using EventManagement.API.DTOs;
using EventManagement.API.Models;
using EventManagement.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EventController : ControllerBase
{
    private readonly IEventService _events;

    public EventController(IEventService events) => _events = events;

    // Anyone can browse published events (organisers/admins also see drafts they may manage).
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetEvents([FromQuery] EventQuery query) =>
        Ok(await _events.GetEventsAsync(query, User.TryActor()));

    [AllowAnonymous]
    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories() => Ok(await _events.GetCategoriesAsync());

    [AllowAnonymous]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetEvent(int id) =>
        this.ToActionResult(await _events.GetEventAsync(id, User.TryActor()));

    [Authorize(Roles = AppRoles.OrganiserOrAdmin)]
    [HttpPost]
    public async Task<IActionResult> Create(EventRequest request) =>
        this.ToActionResult(await _events.CreateAsync(request, User.ToActor()!));

    [Authorize(Roles = AppRoles.OrganiserOrAdmin)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, EventRequest request) =>
        this.ToActionResult(await _events.UpdateAsync(id, request, User.ToActor()!));

    [Authorize(Roles = AppRoles.OrganiserOrAdmin)]
    [HttpPost("{id:int}/publish")]
    public async Task<IActionResult> Publish(int id) =>
        this.ToActionResult(await _events.PublishAsync(id, User.ToActor()!));

    [Authorize(Roles = AppRoles.OrganiserOrAdmin)]
    [HttpPost("{id:int}/complete")]
    public async Task<IActionResult> Complete(int id) =>
        this.ToActionResult(await _events.CompleteAsync(id, User.ToActor()!));

    [Authorize(Roles = AppRoles.OrganiserOrAdmin)]
    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id) =>
        this.ToActionResult(await _events.CancelAsync(id, User.ToActor()!));

    [Authorize(Roles = AppRoles.OrganiserOrAdmin)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _events.DeleteAsync(id, User.ToActor()!);
        return result.Succeeded ? NoContent() : this.ToActionResult(result);
    }
}
