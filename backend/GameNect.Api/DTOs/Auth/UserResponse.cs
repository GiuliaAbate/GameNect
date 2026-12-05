namespace GameNect.Api.DTOs.Auth;

// Informazioni pbubliche dell'utente autenticato
public class UserResponse
{
    public int UserId { get; set; }

    public string Username { get; set; } = null!;

    public string DisplayName { get; set; } = null!;

    public string? AvatarUrl { get; set; }

    public bool IsPrivate { get; set; }
}
