using System.ComponentModel.DataAnnotations;

namespace EventManagement.API.DTOs;

public class EventRequest : IValidatableObject
{
    [Required, StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Category { get; set; } = "General";

    [Required]
    public DateTime StartDate { get; set; }

    [Required]
    public DateTime EndDate { get; set; }

    [Required, StringLength(300)]
    public string Location { get; set; } = string.Empty;

    [Range(1, 100000)]
    public int Capacity { get; set; }

    [Range(0, 1000000)]
    public decimal Price { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDate <= StartDate)
            yield return new ValidationResult("End date must be after the start date.", new[] { nameof(EndDate) });
    }
}

public record EventDto(
    int Id,
    string Title,
    string Description,
    string Category,
    DateTime StartDate,
    DateTime EndDate,
    string Location,
    int Capacity,
    decimal Price,
    string Status,
    int BookedSeats,
    int AvailableSeats,
    int WaitlistCount,
    int? OrganiserId,
    string? OrganiserName,
    DateTime CreatedAt);

public class EventQuery
{
    public string? Search { get; set; }
    public string? Category { get; set; }
    public string? Status { get; set; }

    /// <summary>When true, organisers only see events they own.</summary>
    public bool Mine { get; set; }
}
