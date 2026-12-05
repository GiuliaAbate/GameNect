using System.ComponentModel.DataAnnotations;

namespace GameNect.Api.DTOs.Users;

// DTO per modifica profilo
public class UpdateProfile
{
    [StringLength(30, MinimumLength = 3)] public string? Username { get; set; }

    [StringLength(50, MinimumLength = 1)] public string? DisplayName { get; set; }

    [StringLength(500)] public string? Bio { get; set; }

    [StringLength(2048)] public string? AvatarUrl { get; set; }

    [StringLength(2048)] public string? CoverUrl { get; set; }

    public bool? IsPrivate { get; set; }
}
