using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Kursplassen.Dtos;
using Microsoft.IdentityModel.Tokens;

namespace Kursplassen.Services;

public sealed class JwtTokenService(SymmetricSecurityKey signingKey)
{
    public const string Issuer = "Kursplassen";
    public const string Audience = "Kursplassen.Api";

    public LoginResponse CreateToken(RegisterResponse account)
    {
        var now = DateTime.UtcNow;
        var expiresAtUtc = now.AddMinutes(30);

        Claim[] claims =
        [
            new(ClaimTypes.NameIdentifier, account.Id.ToString()),
            new(ClaimTypes.Name, account.DisplayName),
            new(ClaimTypes.Email, account.Email),
            new(ClaimTypes.Role, account.Role)
        ];

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAtUtc,
            signingCredentials: new SigningCredentials(
                signingKey, SecurityAlgorithms.HmacSha256));

        return new LoginResponse(
            new JwtSecurityTokenHandler().WriteToken(token),
            "Bearer",
            expiresAtUtc,
            account);
    }
}