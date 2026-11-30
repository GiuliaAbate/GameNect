using System.ComponentModel.DataAnnotations;

namespace GameNect.Api.DTOs.Users;

// DTO per modifica profilo
public class UpdateProfile
{
    [Required]
    [StringLength(30, MinimumLength = 3)]
    public string Username { get; set; } = null!;

    [StringLength(500)] public string? Bio { get; set; }

    [StringLength(2048)] public string? AvatarUrl { get; set; }

    [StringLength(2048)] public string? CoverUrl { get; set; }

    public bool IsPrivate { get; set; }
}