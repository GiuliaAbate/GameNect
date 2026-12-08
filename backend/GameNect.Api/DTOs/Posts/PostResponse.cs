namespace GameNect.Api.DTOs.Posts;

public class PostResponse
{
    public int PostId { get; set; }

    public int AuthorUserId { get; set; }

    public string Username { get; set; } = null!;

    public string DisplayName { get; set; } = null!;

    public string? AvatarUrl { get; set; }

    public string Content { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
