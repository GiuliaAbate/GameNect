namespace GameNect.Api.DTOs.Follows;

// DTO per mostrare le richieste ricevute
public class FollowRequestResponse
{
    public int FollowerUserId { get; set; }

    public string Username { get; set; } = null!;
    public string DisplayName { get; set; } = null!;

    public string? AvatarUrl { get; set; }

    public DateTime CreatedAt { get; set; }
}