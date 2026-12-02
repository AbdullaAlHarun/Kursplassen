namespace Kursplassen.Dtos;

public record RegisterResponse(
    Guid Id,
    string Email,
    string DisplayName,
    string Role);