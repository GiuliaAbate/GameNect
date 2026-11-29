namespace GameNect.Api.DTOs.Auth;

// Risposta restituita
public class AuthResponse
{
    public string AccessToken { get; set; } = null!;

    public string TokenType { get; set; } = "Bearer";

    public DateTime ExpiresAt { get; set; }

    public UserResponse User { get; set; } = null!;
}