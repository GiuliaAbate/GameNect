using GameNect.Api.Context;
using GameNect.Api.DTOs.Users;
using GameNect.Api.Helpers;
using GameNect.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace GameNect.Api.Services;

public interface IUserService
{
    Task<PersonalProfile?> GetPersonalProfileAsync(int userId);
    Task<UserProfile?> GetUserProfileAsync(string username);
    Task<PersonalProfile> UpdatePersonalProfileAsync(int userId, UpdateProfile request);
    Task DeletePersonalProfileAsync(int userId);
}

public class UserService : IUserService
{
    private readonly GameNectDbContext _context;

    public UserService(GameNectDbContext context)
    {
        _context = context;
    }

    // GET informazioni personali del proprio profilo
    public async Task<PersonalProfile?> GetPersonalProfileAsync(int userId)
    {
        var personalProfile = await _context.Users
            .Where(u => u.UserId == userId && u.DeletedAt == null)
            .Select(u => new PersonalProfile
            {
                UserId = u.UserId,
                Email = u.Email,
                Username = u.Username,
                DisplayName = u.DisplayName,
                Bio = u.Bio,
                AvatarUrl = u.AvatarUrl,
                CoverUrl = u.CoverUrl,
                IsPrivate = u.IsPrivate,
                CreatedAt = u.CreatedAt
            })
            .FirstOrDefaultAsync();

        if (personalProfile == null)
            throw new ApiException(ExceptionError.NotFound, "Utente non trovato");

        return personalProfile;
    }

    // GET informazioni profilo di un altro utente
    public async Task<UserProfile?> GetUserProfileAsync(string username)
    {
        var user = await _context.Users
            .Where(u => u.Username == username && u.DeletedAt == null && u.IsPrivate == false)
            .Select(u => new UserProfile
            {
                Username = u.Username,
                DisplayName = u.DisplayName,
                Bio = u.Bio,
                AvatarUrl = u.AvatarUrl,
                CoverUrl = u.CoverUrl,
                IsPrivate = u.IsPrivate
            })
            .FirstOrDefaultAsync();

        if (user == null)
            throw new ApiException(
                ExceptionError.NotFound,
                "Utente non trovato"
            );

        return user;
    }

    // PATCH per aggiornare campi del profilo
    public async Task<PersonalProfile> UpdatePersonalProfileAsync(int userId, UpdateProfile request)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u =>
                u.UserId == userId &&
                u.DeletedAt == null);

        if (user == null)
            throw new ApiException(
                ExceptionError.NotFound,
                "Utente non trovato");

        // Username
        if (request.Username != null)
        {
            var username = request.Username.Trim();

            if (username.Length is < 3 or > 30)
                throw new ApiException(
                    ExceptionError.BadRequest,
                    "Lo username deve avere tra 3 e 30 caratteri.");

            var usernameExists = await _context.Users
                .AnyAsync(u =>
                    u.UserId != userId &&
                    u.Username == username &&
                    u.DeletedAt == null);

            if (usernameExists)
                throw new ApiException(
                    ExceptionError.Conflict,
                    "Username già utilizzato");

            user.Username = username;
        }

        if (request.DisplayName != null)
        {
            var displayName = request.DisplayName.Trim();

            if (string.IsNullOrWhiteSpace(displayName))
                throw new ApiException(
                    ExceptionError.BadRequest,
                    "Il nome visualizzato non può essere vuoto.");

            if (displayName.Length > 50)
                throw new ApiException(
                    ExceptionError.BadRequest,
                    "Il nome visualizzato può avere al massimo 50 caratteri.");

            user.DisplayName = displayName;
        }

        // Bio
        if (request.Bio != null)
            user.Bio = string.IsNullOrWhiteSpace(request.Bio)
                ? null
                : request.Bio.Trim();

        // Avatar
        if (request.AvatarUrl != null)
            user.AvatarUrl = string.IsNullOrWhiteSpace(request.AvatarUrl)
                ? null
                : request.AvatarUrl.Trim();

        // Cover
        if (request.CoverUrl != null)
            user.CoverUrl = string.IsNullOrWhiteSpace(request.CoverUrl)
                ? null
                : request.CoverUrl.Trim();

        // Privacy
        if (request.IsPrivate.HasValue)
            user.IsPrivate = request.IsPrivate.Value;

        user.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return new PersonalProfile
        {
            UserId = user.UserId,
            Username = user.Username,
            DisplayName = user.DisplayName,
            Email = user.Email,
            Bio = user.Bio,
            AvatarUrl = user.AvatarUrl,
            CoverUrl = user.CoverUrl,
            IsPrivate = user.IsPrivate,
            CreatedAt = user.CreatedAt
        };
    }

    // DELETE del profilo
    public async Task DeletePersonalProfileAsync(int userId)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u =>
                u.UserId == userId &&
                u.DeletedAt == null);

        if (user == null)
            throw new ApiException(
                ExceptionError.NotFound,
                "Utente non trovato");

        var now = DateTime.UtcNow;

        user.DeletedAt = now;
        user.UpdatedAt = now;

        await _context.SaveChangesAsync();
    }
}
