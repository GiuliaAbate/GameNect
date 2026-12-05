using System.Security.Claims;
using GameNect.Api.Context;
using GameNect.Api.DTOs.Auth;
using GameNect.Api.Entities;
using GameNect.Api.Helpers;
using GameNect.Api.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GameNect.Api.Services;

// Interfaccia AuthService
public interface IAuthService
{
    Task<UserResponse> RegisterAsync(RegisterRequest request);

    Task<AuthResponse> LoginAsync(LoginRequest request);

    Task<UserResponse?> GetCurrentUserAsync(int userId);
}

// Logica di registrazione e login 
public class AuthService : IAuthService
{
    private readonly GameNectDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;
    private JwtTokenService _jwtTokenService;

    public AuthService(GameNectDbContext context, IPasswordHasher<User> passwordHasher, JwtTokenService jwtTokenService)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<UserResponse> RegisterAsync(RegisterRequest request)
    {
        // Input obbligatori
        if (request is null)
            throw new ApiException(
                ExceptionError.BadRequest,
                "Dati di registrazione mancanti.");

        if (string.IsNullOrWhiteSpace(request.Username))
            throw new ApiException(
                ExceptionError.BadRequest,
                "Username obbligatorio.");

        if (string.IsNullOrWhiteSpace(request.Email))
            throw new ApiException(
                ExceptionError.BadRequest,
                "Email obbligatoria.");

        if (string.IsNullOrWhiteSpace(request.Password))
            throw new ApiException(
                ExceptionError.BadRequest,
                "Password obbligatoria.");

        // Normalizzazione
        var username = request.Username.Trim();
        var email = request.Email.Trim().ToLowerInvariant();
        var displayName = string.IsNullOrWhiteSpace(request.DisplayName)
            ? username
            : request.DisplayName.Trim();

        // Controlli sulla lunghezza
        if (username.Length is < 3 or > 30)
            throw new ApiException(
                ExceptionError.BadRequest,
                "Lo username deve avere tra 3 e 30 caratteri.");

        if (email.Length > 255)
            throw new ApiException(
                ExceptionError.BadRequest,
                "L'email supera la lunghezza consentita.");

        if (displayName.Length > 50)
            throw new ApiException(
                ExceptionError.BadRequest,
                "Il nome visualizzato può avere al massimo 50 caratteri.");

        if (request.Password.Length < 8)
            throw new ApiException(
                ExceptionError.BadRequest,
                "La password deve avere almeno 8 caratteri.");

        // Controllo validità username ed email 
        var usernameExists = await _context.Users
            .AnyAsync(u => u.Username == username && u.DeletedAt == null);

        if (usernameExists)
            throw new ApiException(
                ExceptionError.Conflict,
                "Username già utilizzato.");

        var emailExists = await _context.Users
            .AnyAsync(u => u.Email == email && u.DeletedAt == null);

        if (emailExists)
            throw new ApiException(
                ExceptionError.Conflict,
                "Email già utilizzata.");

        // Creazione utente e generazione dell'Hash
        var user = new User
        {
            Username = username,
            DisplayName = displayName,
            Email = email,
            IsPrivate = false,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        // Salvataggio in database
        _context.Users.Add(user);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            var usernameConflict = await _context.Users
                .AnyAsync(u => u.Username == username && u.DeletedAt == null);

            var emailConflict = await _context.Users
                .AnyAsync(u => u.Email == email && u.DeletedAt == null);

            if (usernameConflict || emailConflict)
                throw new ApiException(
                    ExceptionError.Conflict,
                    "Username o email già utilizzati.");

            throw;
        }

        return new UserResponse
        {
            UserId = user.UserId,
            Username = user.Username,
            DisplayName = user.DisplayName,
            AvatarUrl = user.AvatarUrl,
            IsPrivate = user.IsPrivate
        };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        if (request is null)
            throw new ApiException(
                ExceptionError.BadRequest,
                "Dati di accesso mancanti.");

        var hasUsername = !string.IsNullOrWhiteSpace(request.Username);
        var hasEmail = !string.IsNullOrWhiteSpace(request.Email);

        // Deve essere fornito esattamente uno tra username ed email.
        if (hasUsername == hasEmail)
            throw new ApiException(
                ExceptionError.BadRequest,
                "Inserisci username oppure email.");

        if (string.IsNullOrWhiteSpace(request.Password))
            throw new ApiException(
                ExceptionError.BadRequest,
                "Password obbligatoria.");

        // Normalizzazione e controllo con db di Username/Email
        User? user;
        if (hasEmail)
        {
            var email = request.Email!.Trim().ToLowerInvariant();

            user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email && u.DeletedAt == null);
        }
        else
        {
            var username = request.Username!.Trim();

            user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username && u.DeletedAt == null);
        }

        // Stesso errore per utente inesistente e password errata
        const string credentialsError = "Credenziali non valide.";

        if (user is null)
            throw new ApiException(ExceptionError.Unauthorized, credentialsError);

        var verification = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.Password);

        if (verification == PasswordVerificationResult.Failed)
            throw new ApiException(ExceptionError.Unauthorized, credentialsError);

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
            await _context.SaveChangesAsync();
        }

        var token = _jwtTokenService.GenerateToken(user);

        return new AuthResponse
        {
            AccessToken = token.Token,
            TokenType = "Bearer",
            ExpiresAt = token.ExpiresAt,
            User = new UserResponse
            {
                UserId = user.UserId,
                Username = user.Username,
                DisplayName = user.DisplayName,
                AvatarUrl = user.AvatarUrl,
                IsPrivate = user.IsPrivate
            }
        };
    }

    public async Task<UserResponse?> GetCurrentUserAsync(int userId)
    {
        // Cerca l'ID richiesto, esclude gli utenti eliminati. Se userId non viene trovato, restituisce null.
        return await _context.Users
            .Where(u => u.UserId == userId && u.DeletedAt == null)
            .Select(u => new UserResponse
            {
                UserId = u.UserId,
                Username = u.Username,
                DisplayName = u.DisplayName,
                AvatarUrl = u.AvatarUrl,
                IsPrivate = u.IsPrivate
            })
            .FirstOrDefaultAsync();
    }
}
