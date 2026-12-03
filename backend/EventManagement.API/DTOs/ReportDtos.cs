namespace EventManagement.API.DTOs;

public record DashboardSummary(
    int TotalEvents,
    int PublishedEvents,
    int DraftEvents,
    int CancelledEvents,
    int CompletedEvents,
    int TotalSeats,
    int ConfirmedSeats,
    int WaitlistedBookings,
    int CancelledBookings,
    decimal Revenue,
    double AverageFillRate,
    int? TotalUsers,
    int? TotalOrganisers,
    int? TotalParticipants);

public record EventReportRow(
    int EventId,
    string Title,
    string Category,
    DateTime StartDate,
    string Status,
    int Capacity,
    int ConfirmedSeats,
    int WaitlistedBookings,
    int CancelledBookings,
    int Attended,
    double FillRate,
    decimal Revenue);

public record CategoryReportRow(string Category, int Events, int ConfirmedSeats, decimal Revenue);
