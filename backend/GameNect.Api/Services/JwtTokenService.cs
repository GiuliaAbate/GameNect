using System.Security.Claims;
using System.Text;
using GameNect.Api.Entities;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace GameNect.Api.Services;

public class JwtTokenService
{
    private readonly string _secretKey;
    private readonly string _issuer;
    private readonly string _audience;

    public JwtTokenService(string secretKey, string issuer, string audience)
    {
        _secretKey = secretKey;
        _issuer = issuer;
        _audience = audience;
    }

    // Generazione del token, ritorna una tupla dove: Token è la stringa jwt da restituire, mentre ExpiresAt è l'istante UTC della scadenza.
    // Viene calcolata la scadenza una volta sola per creare il token, riutilizzabile da AuthResponse.ExpiresAt
    public (string Token, DateTime ExpiresAt) GenerateToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Viene calcolato una sola volta e restituito insieme al token
        var expiresAt = DateTime.UtcNow.AddMinutes(30);

        var claims = new ClaimsIdentity(new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Nickname, user.DisplayName)
        });

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = claims,
            Expires = expiresAt,
            Issuer = _issuer,
            Audience = _audience,
            SigningCredentials = credentials
        };

        var handler = new JsonWebTokenHandler();
        var token = handler.CreateToken(descriptor);

        return (token, expiresAt);
    }
}
