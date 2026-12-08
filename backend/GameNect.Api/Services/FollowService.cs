using GameNect.Api.Context;
using GameNect.Api.DTOs.Follows;
using GameNect.Api.Entities;
using GameNect.Api.Helpers;
using GameNect.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace GameNect.Api.Services;

public interface IFollowService
{
    Task<FollowResponse> FollowUserAsync(int followerId, string username);
    Task UnfollowUserAsync(int followerId, string username);
    Task<PaginatedResponse<FollowRequestResponse>> GetFollowRequestsAsync(
        int userId,
        int page = 1,
        int pageSize = PaginationHelper.DefaultPageSize);
    Task AcceptFollowRequestAsync(int currentUserId, int followerId);
    Task RejectFollowRequestAsync(int currentUserId, int followerId);
}

public class FollowService : IFollowService
{
    private readonly GameNectDbContext _context;

    public FollowService(GameNectDbContext context)
    {
        _context = context;
    }

    // Seguire utente / inviare richiesta
    public async Task<FollowResponse> FollowUserAsync(int followerId, string username)
    {
        // Recuperare destinatario e controllare che esista
        var followedUser = await _context.Users
            .FirstOrDefaultAsync(u =>
                u.Username == username &&
                u.DeletedAt == null);

        if (followedUser == null)
            throw new ApiException(ExceptionError.NotFound, "Utente non trovato");

        // Controllo che non si stia cercando di seguire sè stessi 
        var followedUserId = followedUser.UserId;
        if (followedUserId == followerId)
            throw new ApiException(ExceptionError.BadRequest, "Impossibile seguire sè stessi");

        // Controllo se follow già presente
        var existingFollow = await _context.Follows
            .FirstOrDefaultAsync(f =>
                f.FollowerUserId == followerId &&
                f.FollowedUserId == followedUserId);

        var now = DateTime.UtcNow;

        // Il profilo pubblico accetta subito il follow.
        // Quello privato richiede l'approvazione.
        var newStatus = followedUser.IsPrivate
            ? (byte)FollowStatus.Pending
            : (byte)FollowStatus.Accepted;

        if (existingFollow == null)
        {
            existingFollow = new Follow
            {
                FollowerUserId = followerId,
                FollowedUserId = followedUserId,
                Status = newStatus,
                CreatedAt = now,
                UpdatedAt = now
            };

            _context.Follows.Add(existingFollow);
        }
        else
        {
            if (existingFollow.DeletedAt != null || existingFollow.Status == (byte)FollowStatus.Rejected)
            {
                // Riattiva la relazione o consente un nuovo tentativo.
                existingFollow.Status = newStatus;
                existingFollow.DeletedAt = null;
                existingFollow.UpdatedAt = now;
            }
            else
            {
                switch ((FollowStatus)existingFollow.Status)
                {
                    case FollowStatus.Accepted:
                        throw new ApiException(ExceptionError.Conflict, "Utente già seguito");

                    case FollowStatus.Pending:
                        throw new ApiException(ExceptionError.Conflict, "Richiesta di follow già inviata");

                    default:
                        throw new InvalidOperationException("Stato della relazione non valido");
                }
            }
        }

        await _context.SaveChangesAsync();

        return new FollowResponse
        {
            FollowerUserId = existingFollow.FollowerUserId,
            FollowedUserId = existingFollow.FollowedUserId,
            Status = (FollowStatus)existingFollow.Status,
            CreatedAt = existingFollow.CreatedAt
        };
    }

    // Rimuovere follow o richiesta
    public async Task UnfollowUserAsync(int followerId, string username)
    {
        // Recuperare destinatario e controllare che esista
        var followedUser = await _context.Users
            .FirstOrDefaultAsync(u =>
                u.Username == username &&
                u.DeletedAt == null);

        if (followedUser == null)
            throw new ApiException(ExceptionError.NotFound, "Utente non trovato");

        // Controllo che non si stia tentando di rimuovere sè stessi
        var followedUserId = followedUser.UserId;
        if (followedUserId == followerId)
            throw new ApiException(ExceptionError.BadRequest, "Impossibile rimuovere sè stessi");

        // Cercare la relazione attiva
        var existingFollow = await _context.Follows
            .FirstOrDefaultAsync(f =>
                f.FollowerUserId == followerId &&
                f.FollowedUserId == followedUserId
                && f.DeletedAt == null);

        var now = DateTime.UtcNow;

        // Se non esiste, restituire not found
        if (existingFollow == null)
        {
            throw new ApiException(ExceptionError.NotFound, "Relazione non trovata");
        }
        else
        {
            // Se esiste, valorizzare DeletedAt e UpdatedAt
            existingFollow.UpdatedAt = now;
            existingFollow.DeletedAt = now;

            await _context.SaveChangesAsync();
        }
    }

    // Recuperare richieste ricevute
    public async Task<PaginatedResponse<FollowRequestResponse>> GetFollowRequestsAsync(
        int userId,
        int page,
        int pageSize)
    {
        var offset = PaginationHelper.GetOffset(page, pageSize);

        var query = _context.Follows
            .Where(f => f.FollowedUserId == userId
                        && f.Status == (byte)FollowStatus.Pending
                        && f.DeletedAt == null
                        && f.FollowerUser.DeletedAt == null);

        var totalCount = await query.CountAsync();

        var requests = await query
            .OrderBy(f => f.CreatedAt)
            .ThenBy(f => f.FollowerUserId)
            .Select(f => new FollowRequestResponse
            {
                FollowerUserId = f.FollowerUserId,
                Username = f.FollowerUser.Username,
                DisplayName = f.FollowerUser.DisplayName,
                AvatarUrl = f.FollowerUser.AvatarUrl,
                CreatedAt = f.CreatedAt
            })
            .Skip(offset)
            .Take(pageSize)
            .ToListAsync();

        return PaginationHelper.CreateResponse(requests, page, pageSize, totalCount);
    }

    public async Task AcceptFollowRequestAsync(int currentUserId, int followerId)
    {
        // Controllo relazione
        var existingRelation = await _context.Follows
            .FirstOrDefaultAsync(f =>
                f.FollowerUserId == followerId &&
                f.FollowedUserId == currentUserId &&
                f.DeletedAt == null);

        // Se non esiste
        if (existingRelation == null)
            throw new ApiException(ExceptionError.NotFound, "Richiesta di follow non trovata");

        // Se relazione già gestita e non è Pending
        if (existingRelation.Status != (byte)FollowStatus.Pending)
            throw new ApiException(ExceptionError.Conflict, "La richiesta di follow è già stata gestita");

        existingRelation.Status = (byte)FollowStatus.Accepted;
        existingRelation.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
    }

    public async Task RejectFollowRequestAsync(int currentUserId, int followerId)
    {
        var existingRelation = await _context.Follows
            .FirstOrDefaultAsync(f =>
                f.FollowerUserId == followerId &&
                f.FollowedUserId == currentUserId &&
                f.DeletedAt == null);

        if (existingRelation == null)
            throw new ApiException(ExceptionError.NotFound, "Richiesta di follow non trovata");

        if (existingRelation.Status != (byte)FollowStatus.Pending)
            throw new ApiException(ExceptionError.Conflict, "La richiesta di follow è già stata gestita");

        existingRelation.Status = (byte)FollowStatus.Rejected;
        existingRelation.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
    }
}

// Helper futuro
// public async Task<bool> IsMutualAsync(int followerId, int followedId)
// {
//     // Verifica se followerId segue followedId
//     var isFollowing = await _context.Follows.AnyAsync(f =>
//         f.FollowerUserId == followerId && f.FollowedUserId == followedId);
//
//     // Verifica se followedId segue followerId
//     var isFollowedBy = await _context.Follows.AnyAsync(f =>
//         f.FollowerUserId == followedId && f.FollowedUserId == followerId);
//
//     // Ritorna true solo se entrambe le relazioni esistono
//     return isFollowing && isFollowedBy;
// }
