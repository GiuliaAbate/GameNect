using System.ComponentModel.DataAnnotations;

namespace GameNect.Api.DTOs.Auth;

// Dati ricevuti per la registrazione
public class RegisterRequest
{
    [Required]
    [StringLength(30, MinimumLength = 3)]
    public string Username { get; set; } = null!;

    [Required]
    [EmailAddress]
    [StringLength(255)]
    public string Email { get; set; } = null!;

    [Required] [MinLength(8)] public string Password { get; set; } = null!;
}