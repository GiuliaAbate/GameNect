using System.Globalization;
using GameNect.Api.DTOs.Auth;
using GameNect.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameNect.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    // Registrazione
    [HttpPost("register")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> Register(
        [FromBody] RegisterRequest request)
    {
        var user = await _authService.RegisterAsync(request);

        return StatusCode(StatusCodes.Status201Created, user);
    }

    // Login
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(
        [FromBody] LoginRequest request)
    {
        var user = await _authService.LoginAsync(request);

        return StatusCode(StatusCodes.Status200OK, user);
    }


    // Recuperare utente corrente loggato
    [Authorize]
    [HttpGet("current")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse?>> GetCurrentUser()
    {
        // Si prende l'ID dal claim sub che viene letto.
        var userIdValue = User.FindFirst("sub")?.Value;

        // Se il claim manca o non è un ID valido, risponde 401.
        if (!int.TryParse(
                userIdValue,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var userId)
            || userId <= 0)
            return Unauthorized();

        var user = await _authService.GetCurrentUserAsync(userId);

        // Se il token è valido ma l’account non è più attivo, risponde 404.
        if (user is null)
            return NotFound();

        return Ok(user);
    }
}