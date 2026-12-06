using System.Data;
using Kursplassen.Data;
using Kursplassen.Dtos;
using Kursplassen.Models;
using Microsoft.EntityFrameworkCore;

namespace Kursplassen.Services;

public enum CourseUpdateResult
{
    Updated,
    NotFound,
    CapacityTooLow
}

public enum CourseDeleteResult
{
    Deleted,
    NotFound,
    HasActiveEnrolments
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

        var course = await LockOwnedCourseAsync(courseId, ownerId, cancellationToken);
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

    public async Task<CourseDeleteResult> DeleteAsync(
        Guid courseId,
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted, cancellationToken);

        var course = await LockOwnedCourseAsync(courseId, ownerId, cancellationToken);
        if (course is null)
        {
            return CourseDeleteResult.NotFound;
        }

        var registrations = await db.Registrations
            .Where(registration => registration.CourseId == courseId)
            .ToListAsync(cancellationToken);

        if (registrations.Any(registration => registration.CancelledAtUtc == null))
        {
            return CourseDeleteResult.HasActiveEnrolments;
        }

        // Remove cancelled registrations to satisfy the course foreign key.
        db.Registrations.RemoveRange(registrations);
        db.Courses.Remove(course);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return CourseDeleteResult.Deleted;
    }

    private async Task<Course?> LockOwnedCourseAsync(
        Guid courseId,
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        // Enrolment uses the same course row lock to coordinate seat changes.
        var courses = await db.Courses
            .FromSqlInterpolated(
                $"SELECT * FROM courses WHERE id = {courseId.ToString()} AND owner_user_id = {ownerId.ToString()} FOR UPDATE")
            .ToListAsync(cancellationToken);

        return courses.SingleOrDefault();
    }
}