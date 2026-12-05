using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using GameNect.Api.DTOs.Users;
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

    [HttpGet("{username}")]
    public async Task<UserProfile?> GetUserProfileAsync(string username)
    {
        return await _userService.GetUserProfileAsync(username);
    }

    [Authorize]
    [HttpPatch("me")]
    public async Task<IActionResult> UpdatePersonalProfile(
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

    [Authorize]
    [HttpDelete("me")]
    public async Task<IActionResult> DeletePersonalAccount()
    {
        var userIdValue = User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized();

        await _userService.DeletePersonalProfileAsync(userId);

        return NoContent();
    }
}