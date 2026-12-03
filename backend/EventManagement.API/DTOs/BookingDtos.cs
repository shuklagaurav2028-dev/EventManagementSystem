using System.ComponentModel.DataAnnotations;

namespace EventManagement.API.DTOs;

public class CreateBookingRequest
{
    [Range(1, int.MaxValue)]
    public int EventId { get; set; }

    [Range(1, 5, ErrorMessage = "You can book between 1 and 5 tickets.")]
    public int NumberOfTickets { get; set; } = 1;
}

public record BookingDto(
    int Id,
    int EventId,
    string EventTitle,
    DateTime EventStart,
    string EventLocation,
    string EventStatus,
    int UserId,
    string UserName,
    string UserEmail,
    int NumberOfTickets,
    decimal TotalPrice,
    string Status,
    DateTime BookingDate,
    DateTime? CancelledAt,
    bool Attended,
    DateTime? CheckInTime);

public record NotificationDto(int Id, string Title, string Message, string Type, bool IsRead, DateTime CreatedAt);
