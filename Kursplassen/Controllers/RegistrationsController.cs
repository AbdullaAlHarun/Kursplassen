using System.Data;
using System.Security.Claims;
using Kursplassen.Data;
using Kursplassen.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace Kursplassen.Controllers;

[ApiController]
[Authorize(Roles = nameof(UserRole.Participant))]
[Route("api/courses/{courseId:guid}/registrations")]
public class RegistrationsController(KursplassenDbContext db) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<RegistrationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegistrationResponse>> Register(
        [FromRoute] Guid courseId,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var participantId))
        {
            return Unauthorized();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted, cancellationToken);

        // Lock the course while checking capacity and saving the registration.
        var courses = await db.Courses
            .FromSqlInterpolated(
                $"SELECT * FROM courses WHERE id = {courseId.ToString()} FOR UPDATE")
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var course = courses.SingleOrDefault();
        if (course is null || course.Status != CourseStatus.Published)
        {
            return NotFound();
        }

        var activeRegistrations = db.Registrations.Where(registration =>
            registration.CourseId == courseId && registration.CancelledAtUtc == null);

        if (await activeRegistrations.AnyAsync(
                registration => registration.ParticipantUserId == participantId,
                cancellationToken))
        {
            return AlreadyRegistered();
        }

        if (await activeRegistrations.LongCountAsync(cancellationToken) >= course.Capacity)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "This course is full.");
        }

        var registration = new Registration
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            ParticipantUserId = participantId,
            RegisteredAtUtc = DateTime.UtcNow
        };

        db.Registrations.Add(registration);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is MySqlException { Number: 1062 })
        {
            return AlreadyRegistered();
        }

        await transaction.CommitAsync(cancellationToken);

        return StatusCode(
            StatusCodes.Status201Created,
            new RegistrationResponse(registration.Id, courseId, registration.RegisteredAtUtc));
    }

    private ObjectResult AlreadyRegistered() => Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "You are already registered for this course.");
}

public record RegistrationResponse(Guid Id, Guid CourseId, DateTime RegisteredAtUtc);