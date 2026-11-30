namespace Kursplassen.Models;

public class Registration
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public Guid ParticipantUserId { get; set; }
    public User Participant { get; set; } = null!;

    public DateTime RegisteredAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }

    public Guid? ActiveParticipantUserId { get; private set; }
}