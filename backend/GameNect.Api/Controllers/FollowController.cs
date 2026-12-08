using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using GameNect.Api.DTOs.Follows;
using GameNect.Api.Helpers;
using GameNect.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameNect.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FollowController : ControllerBase
{
    private readonly IFollowService _followService;

    public FollowController(IFollowService followService)
    {
        _followService = followService;
    }

    [Authorize]
    [HttpPost("{username}/follow")]
    [ProducesResponseType(typeof(FollowResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FollowResponse>> FollowUserAsync(string username)
    {
        var userId = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!int.TryParse(userId, out var followerId))
            return Unauthorized();

        var result = await _followService.FollowUserAsync(followerId, username);
        return Ok(result);
    }

    [Authorize]
    [HttpDelete("{username}/unfollow")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UnfollowUserAsync(string username)
    {
        var userId = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!int.TryParse(userId, out var followerId))
            return Unauthorized();

        await _followService.UnfollowUserAsync(followerId, username);
        return NoContent();
    }

    [Authorize]
    [HttpGet("requests")]
    [ProducesResponseType(typeof(PaginatedResponse<FollowRequestResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PaginatedResponse<FollowRequestResponse>>> GetFollowRequestsAsync(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationHelper.DefaultPageSize)
    {
        var currentUserIdValue = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!int.TryParse(currentUserIdValue, out var currentUserId))
            return Unauthorized();

        var requests = await _followService.GetFollowRequestsAsync(currentUserId, page, pageSize);
        return Ok(requests);
    }

    [Authorize]
    [HttpPost("requests/{followerId}/accept")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> AcceptFollowRequestAsync(int followerId)
    {
        var currentUserIdValue = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!int.TryParse(currentUserIdValue, out var userId))
            return Unauthorized();

        await _followService.AcceptFollowRequestAsync(userId, followerId);
        return NoContent();
    }

    [Authorize]
    [HttpPost("requests/{followerId}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> RejectFollowRequestAsync(int followerId)
    {
        var currentUserIdValue = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!int.TryParse(currentUserIdValue, out var userId))
            return Unauthorized();

        await _followService.RejectFollowRequestAsync(userId, followerId);
        return NoContent();
    }
}
