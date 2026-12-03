namespace EventManagement.API.Models;

public class Event
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = "General";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Location { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public decimal Price { get; set; }

    /// <summary>Lifecycle: Draft -> Published -> Completed | Cancelled</summary>
    public string Status { get; set; } = EventStatuses.Draft;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int? OrganiserId { get; set; }
    public User? Organiser { get; set; }

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
