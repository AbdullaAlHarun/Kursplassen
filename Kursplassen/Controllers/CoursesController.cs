using System.Security.Claims;
using Kursplassen.Data;
using Kursplassen.Dtos;
using Kursplassen.Models;
using Kursplassen.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kursplassen.Controllers;

[ApiController]
[Route("api/courses")]
public class CoursesController(
    KursplassenDbContext db,
    CourseService courseService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CourseSummary>>> GetCourses(
        CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;

        var courses = await db.Courses
            .AsNoTracking()
            .Where(course => course.Status == CourseStatus.Published
                && course.StartsAtUtc > nowUtc)
            .OrderBy(course => course.StartsAtUtc)
            .ThenBy(course => course.Id)
            .Select(course => new CourseSummary(
                course.Id,
                course.Title,
                course.Description,
                DateTime.SpecifyKind(course.StartsAtUtc, DateTimeKind.Utc),
                DateTime.SpecifyKind(course.EndsAtUtc, DateTimeKind.Utc),
                course.Location,
                course.Capacity))
            .ToListAsync(cancellationToken);

        return Ok(courses);
    }

    [HttpGet("{courseId:guid}")]
    [ProducesResponseType<CourseDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseDetails>> GetCourse(
        [FromRoute] Guid courseId,
        CancellationToken cancellationToken)
    {
        Guid? instructorId = User.IsInRole(nameof(UserRole.Instructor))
            && Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : null;

        var course = await db.Courses
            .AsNoTracking()
            .Where(course => course.Id == courseId
                && (course.Status == CourseStatus.Published
                    || course.OwnerUserId == instructorId))
            .Select(course => new
            {
                course.Id,
                course.Title,
                course.Description,
                course.StartsAtUtc,
                course.EndsAtUtc,
                course.Location,
                course.Capacity,
                ActiveEnrolments = db.Registrations.LongCount(registration =>
                    registration.CourseId == course.Id
                    && registration.CancelledAtUtc == null)
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (course is null)
        {
            return NotFound();
        }

        return Ok(new CourseDetails(
            course.Id,
            course.Title,
            course.Description,
            DateTime.SpecifyKind(course.StartsAtUtc, DateTimeKind.Utc),
            DateTime.SpecifyKind(course.EndsAtUtc, DateTimeKind.Utc),
            course.Location,
            course.Capacity,
            course.ActiveEnrolments,
            Math.Max(0L, course.Capacity - course.ActiveEnrolments)));
    }

    [Authorize(Roles = nameof(UserRole.Instructor))]
    [HttpPost]
    [ProducesResponseType<CreateCourseResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CreateCourseResponse>> CreateCourse(
        [FromBody] CreateCourseRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var ownerId))
        {
            return Unauthorized();
        }

        if (request.StartsAtUtc is not { } startsAt
            || request.EndsAtUtc is not { } endsAt
            || endsAt <= startsAt)
        {
            ModelState.AddModelError(
                nameof(request.EndsAtUtc),
                "The end time must be after the start time.");

            return ValidationProblem(ModelState);
        }

        var now = DateTime.UtcNow;
        var course = new Course
        {
            Id = Guid.NewGuid(),
            OwnerUserId = ownerId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            StartsAtUtc = startsAt.UtcDateTime,
            EndsAtUtc = endsAt.UtcDateTime,
            Location = request.Location.Trim(),
            Capacity = request.Capacity,
            Status = CourseStatus.Draft,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        db.Courses.Add(course);
        await db.SaveChangesAsync(cancellationToken);

        return StatusCode(
            StatusCodes.Status201Created,
            new CreateCourseResponse(course.Id, course.Status.ToString()));
    }

    [Authorize(Roles = nameof(UserRole.Instructor))]
    [HttpPut("{courseId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateCourse(
        [FromRoute] Guid courseId,
        [FromBody] CreateCourseRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var ownerId))
        {
            return Unauthorized();
        }

        if (request.StartsAtUtc is not { } startsAt
            || request.EndsAtUtc is not { } endsAt
            || endsAt <= startsAt)
        {
            ModelState.AddModelError(
                nameof(request.EndsAtUtc),
                "The end time must be after the start time.");

            return ValidationProblem(ModelState);
        }

        var result = await courseService.UpdateAsync(
            courseId,
            ownerId,
            request,
            startsAt.UtcDateTime,
            endsAt.UtcDateTime,
            cancellationToken);

        return result switch
        {
            CourseUpdateResult.Updated => NoContent(),
            CourseUpdateResult.NotFound => NotFound(),
            CourseUpdateResult.CapacityTooLow => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Capacity cannot be lower than the number of active enrolments."),
            _ => throw new InvalidOperationException("Unexpected course update result.")
        };
    }

    [Authorize(Roles = nameof(UserRole.Instructor))]
    [HttpDelete("{courseId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteCourse(
        [FromRoute] Guid courseId,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var ownerId))
        {
            return Unauthorized();
        }

        var result = await courseService.DeleteAsync(courseId, ownerId, cancellationToken);

        return result switch
        {
            CourseDeleteResult.Deleted => NoContent(),
            CourseDeleteResult.NotFound => NotFound(),
            CourseDeleteResult.HasActiveEnrolments => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Courses with active enrolments cannot be deleted."),
            _ => throw new InvalidOperationException("Unexpected course delete result.")
        };
    }

    [Authorize(Roles = nameof(UserRole.Instructor))]
    [HttpPost("{id:guid}/publish")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PublishCourse(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var ownerId))
        {
            return Unauthorized();
        }

        var course = await db.Courses.SingleOrDefaultAsync(
            course => course.Id == id && course.OwnerUserId == ownerId,
            cancellationToken);

        if (course is null)
        {
            return NotFound();
        }

        if (course.Status == CourseStatus.Published)
        {
            return NoContent();
        }

        if (course.Status != CourseStatus.Draft)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Only draft courses can be published.");
        }

        course.Status = CourseStatus.Published;
        course.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return NoContent();
    }
}