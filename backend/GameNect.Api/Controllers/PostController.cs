using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using GameNect.Api.DTOs.Posts;
using GameNect.Api.Helpers;
using GameNect.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameNect.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PostController : ControllerBase
{
    private readonly IPostService _postService;

    public PostController(IPostService postService)
    {
        _postService = postService;
    }

    [Authorize]
    [HttpPost("post")]
    [ProducesResponseType(typeof(PostResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreatePostAsync([FromBody] CreatePostRequest request)
    {
        var userIdValue = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized();

        var post = await _postService.CreatePostAsync(userId, request);

        return CreatedAtAction(nameof(GetPostByIdAsync), new { postId = post.PostId }, post);
    }

    // Senza userId restituisce il feed dei post personali visibili;
    // con userId restituisce i post visibili di quello specifico autore.
    [AllowAnonymous]
    [HttpGet("posts")]
    [ProducesResponseType(typeof(PaginatedResponse<PostResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaginatedResponse<PostResponse>>> GetPostsAsync(
        [FromQuery] int? userId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationHelper.DefaultPageSize)
    {
        var currentUserIdValue = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        int? currentUserId = null;
        if (currentUserIdValue != null)
        {
            if (!int.TryParse(currentUserIdValue, out var parsedUserId))
                return Unauthorized();

            currentUserId = parsedUserId;
        }

        var result = await _postService.GetPostsAsync(userId, currentUserId, page, pageSize);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("posts/{postId:int}")]
    [ProducesResponseType(typeof(PostResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PostResponse>> GetPostByIdAsync(int postId)
    {
        var currentUserIdValue = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        int? currentUserId = null;
        if (currentUserIdValue != null)
        {
            if (!int.TryParse(currentUserIdValue, out var parsedUserId))
                return Unauthorized();

            currentUserId = parsedUserId;
        }

        var post = await _postService.GetPostByIdAsync(postId, currentUserId);
        return Ok(post);
    }


    [Authorize]
    [HttpDelete("post")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePostAsync([FromQuery] int postId)
    {
        var userIdValue = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized();

        await _postService.DeletePostAsync(userId, postId);
        return NoContent();
    }
}
