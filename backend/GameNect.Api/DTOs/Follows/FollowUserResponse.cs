namespace GameNect.Api.DTOs.Follows;

// Mostrare gli utenti nelle liste di follower e following
public class FollowUserResponse
{
    public int UserId { get; set; }

    public string Username { get; set; } = null!;

    public string DisplayName { get; set; } = null!;

    public string? AvatarUrl { get; set; }

    public bool IsPrivate { get; set; }

    // Per sapere se si segue già
    public bool IsFollowedByCurrentUser { get; set; }
}