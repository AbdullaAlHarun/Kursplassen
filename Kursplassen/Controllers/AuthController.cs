using System.Security.Claims;
using Kursplassen.Dtos;
using Kursplassen.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Kursplassen.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    AuthService authService,
    JwtTokenService tokenService) : ControllerBase
{
    [HttpPost("register")]
    [EnableRateLimiting("auth-register")]
    [ProducesResponseType<RegisterResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<RegisterResponse>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var account = await authService.RegisterAsync(request, cancellationToken);

        if (account is null)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "An account with this email already exists.");
        }

        return StatusCode(StatusCodes.Status201Created, account);
    }

    [HttpPost("login")]
    [EnableRateLimiting("auth-login")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var user = await authService.VerifyCredentialsAsync(request, cancellationToken);

        if (user is null)
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid email or password.");
        }

        var account = new RegisterResponse(
            user.Id, user.Email, user.DisplayName, user.Role.ToString());

        return Ok(tokenService.CreateToken(account));
    }

    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType<RegisterResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<RegisterResponse> Me()
    {
        var email = User.FindFirstValue(ClaimTypes.Email);
        var displayName = User.FindFirstValue(ClaimTypes.Name);
        var role = User.FindFirstValue(ClaimTypes.Role);

        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            || email is null || displayName is null || role is null)
        {
            return Unauthorized();
        }

        return Ok(new RegisterResponse(id, email, displayName, role));
    }
}