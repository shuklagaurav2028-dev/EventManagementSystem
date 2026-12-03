namespace EventManagement.API.Models;

/// <summary>Reference table kept from Phase 1 (roles are stored on User.Role as a string).</summary>
public class Role
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

/// <summary>Central place for role names used in [Authorize(Roles = ...)].</summary>
public static class AppRoles
{
    public const string SuperAdmin = "Super Admin";
    public const string Organiser = "Event Organiser";
    public const string Participant = "Participant";

    public const string OrganiserOrAdmin = Organiser + "," + SuperAdmin;

    public static readonly string[] All = { SuperAdmin, Organiser, Participant };
}

public static class EventStatuses
{
    public const string Draft = "Draft";
    public const string Published = "Published";
    public const string Cancelled = "Cancelled";
    public const string Completed = "Completed";
}

public static class BookingStatuses
{
    public const string Confirmed = "Confirmed";
    public const string Waitlisted = "Waitlisted";
    public const string Cancelled = "Cancelled";
}
