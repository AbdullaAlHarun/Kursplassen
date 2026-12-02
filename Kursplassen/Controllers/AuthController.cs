using Kursplassen.Dtos;
using Kursplassen.Services;
using Microsoft.AspNetCore.Mvc;

namespace Kursplassen.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthService authService) : ControllerBase
{
    [HttpPost("register")]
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
}