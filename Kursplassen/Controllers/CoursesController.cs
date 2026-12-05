using Kursplassen.Data;
using Kursplassen.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kursplassen.Controllers;

[ApiController]
[Route("api/courses")]
public class CoursesController(KursplassenDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CourseSummary>>> GetCourses(
        CancellationToken cancellationToken)
    {
        var courses = await db.Courses
            .AsNoTracking()
            .Where(course => course.Status == CourseStatus.Published)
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
}

public record CourseSummary(
    Guid Id,
    string Title,
    string Description,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    string Location,
    uint Capacity);