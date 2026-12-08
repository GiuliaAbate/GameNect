using GameNect.Api.Models.Enums;

namespace GameNect.Api.DTOs.Follows;

// DTO per rispondere alle operazioni di follow e unfollow
public class FollowResponse
{
    public int FollowerUserId { get; set; }

    public int FollowedUserId { get; set; }

    public FollowStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }
}