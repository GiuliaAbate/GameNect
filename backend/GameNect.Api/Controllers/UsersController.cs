using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using GameNect.Api.DTOs.Follows;
using GameNect.Api.DTOs.Users;
using GameNect.Api.Helpers;
using GameNect.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameNect.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    // Prendere informazioni del profilo personale (utente loggato)
    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetPersonalProfileAsync()
    {
        var userIdValue = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized();

        var result = await _userService.GetPersonalProfileAsync(userId);

        return Ok(result);
    }

    // Recuperare informazioni di un profilo tramite username
    [HttpGet("{username}")]
    public async Task<UserProfile?> GetUserProfileAsync(string username)
    {
        return await _userService.GetUserProfileAsync(username);
    }

    // Aggiornamento dati del profilo personale
    [Authorize]
    [HttpPatch("me")]
    public async Task<IActionResult> UpdatePersonalProfileAsync(
        [FromBody] UpdateProfile request)
    {
        var userIdValue = User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized();

        var result = await _userService.UpdatePersonalProfileAsync(
            userId,
            request);

        return Ok(result);
    }

    // Cancellazione account
    [Authorize]
    [HttpDelete("me")]
    public async Task<IActionResult> DeletePersonalAccountAsync()
    {
        var userIdValue = User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized();

        await _userService.DeletePersonalProfileAsync(userId);

        return NoContent();
    }

    [Authorize]
    [HttpGet("{userId:int}/followers")]
    [ProducesResponseType(typeof(PaginatedResponse<FollowUserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaginatedResponse<FollowUserResponse>>> GetFollowersAsync(
        int userId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationHelper.DefaultPageSize)
    {
        var currentUserIdValue = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!int.TryParse(currentUserIdValue, out var currentUserId))
            return Unauthorized();

        var result = await _userService.GetFollowersAsync(userId, currentUserId, page, pageSize);
        return Ok(result);
    }

    [Authorize]
    [HttpGet("{userId:int}/following")]
    [ProducesResponseType(typeof(PaginatedResponse<FollowUserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaginatedResponse<FollowUserResponse>>> GetFollowingAsync(
        int userId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationHelper.DefaultPageSize)
    {
        var currentUserIdValue = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!int.TryParse(currentUserIdValue, out var currentUserId))
            return Unauthorized();

        var result = await _userService.GetFollowingAsync(userId, currentUserId, page, pageSize);
        return Ok(result);
    }
}
