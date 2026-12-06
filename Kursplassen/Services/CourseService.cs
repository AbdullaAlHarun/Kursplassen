using System.Data;
using Kursplassen.Data;
using Kursplassen.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Kursplassen.Services;

public enum CourseUpdateResult
{
    Updated,
    NotFound,
    CapacityTooLow
}

public sealed class CourseService(KursplassenDbContext db)
{
    public async Task<CourseUpdateResult> UpdateAsync(
        Guid courseId,
        Guid ownerId,
        CreateCourseRequest request,
        DateTime startsAtUtc,
        DateTime endsAtUtc,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted, cancellationToken);

        // Use the same course lock as enrolment so the seat count remains valid.
        var courses = await db.Courses
            .FromSqlInterpolated(
                $"SELECT * FROM courses WHERE id = {courseId.ToString()} AND owner_user_id = {ownerId.ToString()} FOR UPDATE")
            .ToListAsync(cancellationToken);

        var course = courses.SingleOrDefault();
        if (course is null)
        {
            return CourseUpdateResult.NotFound;
        }

        var activeEnrolments = await db.Registrations.LongCountAsync(
            registration => registration.CourseId == courseId
                            && registration.CancelledAtUtc == null,
            cancellationToken);

        if (request.Capacity < activeEnrolments)
        {
            return CourseUpdateResult.CapacityTooLow;
        }

        course.Title = request.Title.Trim();
        course.Description = request.Description.Trim();
        course.StartsAtUtc = startsAtUtc;
        course.EndsAtUtc = endsAtUtc;
        course.Location = request.Location.Trim();
        course.Capacity = request.Capacity;
        course.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return CourseUpdateResult.Updated;
    }
}