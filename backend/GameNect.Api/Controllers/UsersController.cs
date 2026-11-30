using GameNect.Api.DTOs.Users;
using GameNect.Api.Services;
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

    [HttpGet("me")]
    public async Task<PersonalProfile?> GetPersonalProfileAsync(int userId)
    {
        return await _userService.GetPersonalProfileAsync(userId);
    }

    [HttpGet("{username}")]
    public async Task<UserProfile?> GetUserProfileAsync(string username)
    {
        return await _userService.GetUserProfileAsync(username);
    }
}