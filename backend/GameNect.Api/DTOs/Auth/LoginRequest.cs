namespace GameNect.Api.DTOs.Auth;

// Credenziali ricevute per il login
public class LoginRequest
{
    public string? Username { get; set; }

    public string? Email { get; set; }

    public string Password { get; set; } = null!;
}