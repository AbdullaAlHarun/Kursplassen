namespace Kursplassen.Dtos;

public record LoginResponse(
    string AccessToken,
    string TokenType,
    DateTime ExpiresAtUtc,
    RegisterResponse Account);