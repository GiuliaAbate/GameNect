using GameNect.Api.Context;
using GameNect.Api.DTOs.Follows;
using GameNect.Api.DTOs.Users;
using GameNect.Api.Entities;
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

    Task<PaginatedResponse<FollowUserResponse>>
        GetFollowersAsync(int userId, int currentUserId, int page = 1,
            int pageSize = PaginationHelper.DefaultPageSize);

    Task<PaginatedResponse<FollowUserResponse>> GetFollowingAsync(int userId, int currentUserId, int page = 1,
        int pageSize = PaginationHelper.DefaultPageSize);
}

public class UserService : IUserService
{
    private readonly GameNectDbContext _context;

    public UserService(GameNectDbContext context)
    {
        _context = context;
    }

    // GET informazioni personali del profilo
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

    // GET recuperare followers
    public async Task<PaginatedResponse<FollowUserResponse>> GetFollowersAsync(int userId, int currentUserId,
        int page, int pageSize)
    {
        // Controllo che utente esista
        var existingUser = await _context.Users
            .FirstOrDefaultAsync(u =>
                u.UserId == userId &&
                u.DeletedAt == null);

        if (existingUser == null)
            throw new ApiException(ExceptionError.NotFound, "Utente non trovato");

        // Verificare che l'utente autenticato abbia i permessi per visualizzare la lista.
        await EnsureCanViewFollowListsAsync(existingUser, currentUserId);

        // Calcolare quanti elementi saltare in base alla pagina richiesta.
        var offset = PaginationHelper.GetOffset(page, pageSize);

        // Recuperare le relazioni di follow attive e accettate
        var query = _context.Follows
            .Where(f =>
                f.FollowedUserId == userId &&
                f.Status == (byte)FollowStatus.Accepted &&
                f.DeletedAt == null &&
                f.FollowerUser.DeletedAt == null);

        var totalCount = await query.CountAsync();

        // Recuperare soltanto gli utenti appartenenti alla pagina richiesta.
        var followers = await query
            .OrderBy(f => f.CreatedAt)
            .ThenBy(f => f.FollowerUserId)
            .Select(f => new FollowUserResponse
            {
                UserId = f.FollowerUser.UserId,
                Username = f.FollowerUser.Username,
                DisplayName = f.FollowerUser.DisplayName,
                AvatarUrl = f.FollowerUser.AvatarUrl,
                IsPrivate = f.FollowerUser.IsPrivate,
                IsFollowedByCurrentUser = _context.Follows.Any(cf =>
                    cf.FollowerUserId == currentUserId &&
                    cf.FollowedUserId == f.FollowerUserId &&
                    cf.Status == (byte)FollowStatus.Accepted &&
                    cf.DeletedAt == null)
            })
            // Saltare gli elementi delle pagine precedenti.
            .Skip(offset)
            // Limitare il risultato al numero massimo di elementi richiesti.
            .Take(pageSize)
            .ToListAsync();

        // Costruzione della risposta con helper
        return PaginationHelper.CreateResponse(followers, page, pageSize, totalCount);
    }

    // GET recuperare followings
    public async Task<PaginatedResponse<FollowUserResponse>> GetFollowingAsync(int userId, int currentUserId,
        int page, int pageSize)
    {
        var existingUser = await _context.Users
            .FirstOrDefaultAsync(u =>
                u.UserId == userId &&
                u.DeletedAt == null);

        if (existingUser == null)
            throw new ApiException(ExceptionError.NotFound, "Utente non trovato");

        var offset = PaginationHelper.GetOffset(page, pageSize);

        await EnsureCanViewFollowListsAsync(existingUser, currentUserId);

        var query = _context.Follows
            .Where(f =>
                f.FollowerUserId == userId &&
                f.Status == (byte)FollowStatus.Accepted &&
                f.DeletedAt == null &&
                f.FollowedUser.DeletedAt == null);

        var totalCount = await query.CountAsync();

        var following = await query
            .OrderBy(f => f.CreatedAt)
            .ThenBy(f => f.FollowedUserId)
            .Select(f => new FollowUserResponse
            {
                UserId = f.FollowedUser.UserId,
                Username = f.FollowedUser.Username,
                DisplayName = f.FollowedUser.DisplayName,
                AvatarUrl = f.FollowedUser.AvatarUrl,
                IsPrivate = f.FollowedUser.IsPrivate,
                IsFollowedByCurrentUser = _context.Follows.Any(cf =>
                    cf.FollowerUserId == currentUserId &&
                    cf.FollowedUserId == f.FollowedUserId &&
                    cf.Status == (byte)FollowStatus.Accepted &&
                    cf.DeletedAt == null)
            })
            .Skip(offset)
            .Take(pageSize)
            .ToListAsync();

        return PaginationHelper.CreateResponse(following, page, pageSize, totalCount);
    }

    private async Task EnsureCanViewFollowListsAsync(User profileUser, int currentUserId)
    {
        if (!profileUser.IsPrivate || profileUser.UserId == currentUserId)
            return;

        var isAcceptedFollower = await _context.Follows.AnyAsync(f =>
            f.FollowerUserId == currentUserId &&
            f.FollowedUserId == profileUser.UserId &&
            f.Status == (byte)FollowStatus.Accepted &&
            f.DeletedAt == null);

        if (!isAcceptedFollower)
            throw new ApiException(
                ExceptionError.Forbidden,
                "Non hai i permessi per visualizzare queste liste.");
    }
}