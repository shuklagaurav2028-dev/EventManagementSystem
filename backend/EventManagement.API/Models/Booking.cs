namespace EventManagement.API.Models;

public class Booking
{
    public int Id { get; set; }

    public int EventId { get; set; }
    public Event? Event { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public DateTime BookingDate { get; set; } = DateTime.UtcNow;
    public int NumberOfTickets { get; set; } = 1;

    /// <summary>Confirmed | Waitlisted | Cancelled</summary>
    public string Status { get; set; } = BookingStatuses.Confirmed;
    public DateTime? CancelledAt { get; set; }

    // Attendance tracking
    public bool Attended { get; set; }
    public DateTime? CheckInTime { get; set; }

    // Reminder job flag
    public bool ReminderSent { get; set; }
}
