using Kursplassen.Data;
using Kursplassen.Dtos;
using Kursplassen.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace Kursplassen.Services;

public class AuthService(
    KursplassenDbContext db,
    IPasswordHasher<User> passwordHasher)
{
    public async Task<RegisterResponse?> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = request.Email.Trim().ToLowerInvariant(),
            DisplayName = request.DisplayName.Trim(),
            Role = UserRole.Participant,
            CreatedAtUtc = DateTime.UtcNow
        };

        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is MySqlException { Number: 1062 })
        {
            return null;
        }

        return new RegisterResponse(
            user.Id, user.Email, user.DisplayName, user.Role.ToString());
    }
}