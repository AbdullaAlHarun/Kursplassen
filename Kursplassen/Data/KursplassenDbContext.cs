using Kursplassen.Models;
using Microsoft.EntityFrameworkCore;

namespace Kursplassen.Data;

public class KursplassenDbContext(DbContextOptions<KursplassenDbContext> options)
    : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Registration> Registrations => Set<Registration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var users = modelBuilder.Entity<User>();

        users.ToTable("users");
        users.HasKey(user => user.Id);

        users.Property(user => user.Id)
            .HasColumnName("id")
            .HasColumnType("char(36)");

        users.Property(user => user.Email)
            .HasColumnName("email")
            .HasMaxLength(254)
            .IsRequired();

        users.Property(user => user.PasswordHash)
            .HasColumnName("password_hash")
            .HasMaxLength(255)
            .IsRequired();

        users.Property(user => user.DisplayName)
            .HasColumnName("display_name")
            .HasMaxLength(120)
            .IsRequired();

        users.Property(user => user.Role)
            .HasColumnName("role")
            .HasConversion<string>()
            .HasColumnType("enum('Participant','Instructor')");

        users.Property(user => user.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .HasColumnType("datetime(6)");

        users.HasIndex(user => user.Email).IsUnique();

        var courses = modelBuilder.Entity<Course>();

        courses.ToTable("courses");
        courses.HasKey(course => course.Id);

        courses.Property(course => course.Id)
            .HasColumnName("id")
            .HasColumnType("char(36)");

        courses.Property(course => course.OwnerUserId)
            .HasColumnName("owner_user_id")
            .HasColumnType("char(36)");

        courses.Property(course => course.Title)
            .HasColumnName("title")
            .HasMaxLength(180)
            .IsRequired();

        courses.Property(course => course.Description)
            .HasColumnName("description")
            .HasColumnType("text")
            .IsRequired();

        courses.Property(course => course.StartsAtUtc)
            .HasColumnName("starts_at_utc")
            .HasColumnType("datetime(6)");

        courses.Property(course => course.EndsAtUtc)
            .HasColumnName("ends_at_utc")
            .HasColumnType("datetime(6)");

        courses.Property(course => course.Location)
            .HasColumnName("location")
            .HasMaxLength(180)
            .IsRequired();

        courses.Property(course => course.Capacity)
            .HasColumnName("capacity")
            .HasColumnType("int unsigned");

        courses.Property(course => course.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasColumnType("enum('Draft','Published','Cancelled')");

        courses.Property(course => course.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .HasColumnType("datetime(6)");

        courses.Property(course => course.UpdatedAtUtc)
            .HasColumnName("updated_at_utc")
            .HasColumnType("datetime(6)");

        courses.HasOne(course => course.Owner)
            .WithMany()
            .HasForeignKey(course => course.OwnerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        var registrations = modelBuilder.Entity<Registration>();

        registrations.ToTable("registrations");
        registrations.HasKey(registration => registration.Id);

        registrations.Property(registration => registration.Id)
            .HasColumnName("id")
            .HasColumnType("char(36)");

        registrations.Property(registration => registration.CourseId)
            .HasColumnName("course_id")
            .HasColumnType("char(36)");

        registrations.Property(registration => registration.ParticipantUserId)
            .HasColumnName("participant_user_id")
            .HasColumnType("char(36)");

        registrations.Property(registration => registration.RegisteredAtUtc)
            .HasColumnName("registered_at_utc")
            .HasColumnType("datetime(6)");

        registrations.Property(registration => registration.CancelledAtUtc)
            .HasColumnName("cancelled_at_utc")
            .HasColumnType("datetime(6)");

        registrations.Property(registration => registration.ActiveParticipantUserId)
            .HasColumnName("active_participant_user_id")
            .HasColumnType("char(36)")
            .HasComputedColumnSql(
                "CASE WHEN `cancelled_at_utc` IS NULL THEN `participant_user_id` ELSE NULL END",
                stored: true);

        registrations.HasOne(registration => registration.Course)
            .WithMany()
            .HasForeignKey(registration => registration.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        registrations.HasOne(registration => registration.Participant)
            .WithMany()
            .HasForeignKey(registration => registration.ParticipantUserId)
            .OnDelete(DeleteBehavior.Restrict);

        registrations.HasIndex(registration => new
        {
            registration.CourseId,
            registration.ActiveParticipantUserId
        }).IsUnique();
    }
}