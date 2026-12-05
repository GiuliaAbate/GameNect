namespace GameNect.Api.DTOs.Users;

// DTO per informazioni profilo visualizzabile da altri
public class UserProfile
{
    public int UserId { get; set; }
    public string Username { get; set; } = null!;
    public string DisplayName { get; set; } = null!;
    public string? Bio { get; set; }
    public string? AvatarUrl { get; set; }
    public string? CoverUrl { get; set; }
    public bool IsPrivate { get; set; }
    public DateTime CreatedAt { get; set; }
}

// Sottoclasse che eredita classe principale per informazioni del profilo completo per il proprietario
public class PersonalProfile : UserProfile
{
    public string Email { get; set; } = null!; // Solo email visibile in più
}
