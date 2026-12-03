using System.Security.Claims;
using EventManagement.API.Models;

namespace EventManagement.API.Common;

public static class ClaimsExtensions
{
    public static int? GetUserId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(raw, out var id) ? id : null;
    }

    public static Actor? ToActor(this ClaimsPrincipal user)
    {
        var id = user.GetUserId();
        var role = user.FindFirstValue("role") ?? user.FindFirstValue(ClaimTypes.Role);
        return id is null || role is null ? null : new Actor(id.Value, role);
    }

    /// <summary>Actor for endpoints that allow anonymous access (null if not logged in).</summary>
    public static Actor? TryActor(this ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true ? user.ToActor() : null;
}
