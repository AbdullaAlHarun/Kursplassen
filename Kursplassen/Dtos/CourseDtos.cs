using System.ComponentModel.DataAnnotations;

namespace Kursplassen.Dtos;

public record CourseSummary(
    Guid Id,
    string Title,
    string Description,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    string Location,
    uint Capacity);

public record CourseDetails(
    Guid Id,
    string Title,
    string Description,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    string Location,
    uint Capacity,
    long ActiveEnrolments,
    long AvailableSeats);

public sealed class CreateCourseRequest
{
    [Required, StringLength(180)]
    public string Title { get; init; } = string.Empty;

    [Required, StringLength(16000)]
    public string Description { get; init; } = string.Empty;

    [Required]
    public DateTimeOffset? StartsAtUtc { get; init; }

    [Required]
    public DateTimeOffset? EndsAtUtc { get; init; }

    [Required, StringLength(180)]
    public string Location { get; init; } = string.Empty;

    [Range(typeof(uint), "1", "4294967295")]
    public uint Capacity { get; init; }
}

public record CreateCourseResponse(Guid Id, string Status);