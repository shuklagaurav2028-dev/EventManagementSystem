using System.Text;
using EventManagement.API.Common;
using EventManagement.API.Models;
using EventManagement.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.API.Controllers;

[ApiController]
[Authorize(Roles = AppRoles.OrganiserOrAdmin)]
[Route("api/[controller]")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reports;

    public ReportsController(IReportService reports) => _reports = reports;

    [HttpGet("summary")]
    public async Task<IActionResult> Summary() => Ok(await _reports.GetSummaryAsync(User.ToActor()!));

    [HttpGet("events")]
    public async Task<IActionResult> Events() => Ok(await _reports.GetEventReportAsync(User.ToActor()!));

    [HttpGet("categories")]
    public async Task<IActionResult> Categories() => Ok(await _reports.GetCategoryReportAsync(User.ToActor()!));

    [HttpGet("events/{eventId:int}/attendance.csv")]
    public async Task<IActionResult> AttendanceCsv(int eventId)
    {
        var result = await _reports.GetAttendanceCsvAsync(eventId, User.ToActor()!);
        if (!result.Succeeded) return this.ToActionResult(result);

        // UTF-8 BOM so Excel opens non-English names correctly.
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(result.Value!)).ToArray();
        return File(bytes, "text/csv", $"attendance-event-{eventId}.csv");
    }
}
