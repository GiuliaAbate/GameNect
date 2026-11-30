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

        if (user.IsPrivate == true)
            throw new ApiException(
                ExceptionError.Forbidden,
                "Utente privato"
            );

        return user;
    }
}