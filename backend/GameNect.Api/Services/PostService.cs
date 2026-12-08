using GameNect.Api.Context;
using GameNect.Api.DTOs.Posts;
using GameNect.Api.Entities;
using GameNect.Api.Helpers;
using GameNect.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace GameNect.Api.Services;

public interface IPostService
{
    Task<PostResponse> CreatePostAsync(int userId, CreatePostRequest request);

    Task<PaginatedResponse<PostResponse>> GetPostsAsync(int? authorUserId, int? currentUserId, int page = 1,
        int pageSize = PaginationHelper.DefaultPageSize);

    Task<PostResponse> GetPostByIdAsync(int postId, int? currentUserId);

    Task DeletePostAsync(int userId, int postId);
}

public class PostService : IPostService
{
    private readonly GameNectDbContext _context;

    public PostService(GameNectDbContext context)
    {
        _context = context;
    }

    // Creazione post
    public async Task<PostResponse> CreatePostAsync(int userId, CreatePostRequest request)
    {
        // Verificare che l'autore esista e non sia eliminato.
        var author = await _context.Users
            .FirstOrDefaultAsync(u =>
                u.UserId == userId &&
                u.DeletedAt == null);

        if (author == null)
            throw new ApiException(ExceptionError.NotFound, "Utente non trovato");

        // Normalizzare il contenuto e verificarne la lunghezza effettiva.
        var content = request.Content?.Trim();
        if (string.IsNullOrWhiteSpace(content) || content.Length > 2000)
            throw new ApiException(ExceptionError.BadRequest, "Contenuto non valido.");

        var now = DateTime.UtcNow;

        // Creare un nuovo post personale.
        var post = new Post
        {
            AuthorUserId = userId,
            Content = content,
            CommunityId = null,
            CreatedAt = now
        };

        _context.Posts.Add(post);

        await _context.SaveChangesAsync();

        return new PostResponse
        {
            PostId = post.PostId,
            AuthorUserId = author.UserId,
            Content = post.Content,
            Username = author.Username,
            DisplayName = author.DisplayName,
            AvatarUrl = author.AvatarUrl,
            CreatedAt = post.CreatedAt
        };
    }

    // Recupero post
    public async Task<PaginatedResponse<PostResponse>> GetPostsAsync(int? authorUserId, int? currentUserId, int page = 1,
        int pageSize = PaginationHelper.DefaultPageSize)
    {
        // Quando si richiede il profilo di un autore specifico, verificarne l'esistenza.
        if (authorUserId.HasValue)
        {
            var authorExists = await _context.Users
                .AsNoTracking()
                .AnyAsync(u => u.UserId == authorUserId.Value && u.DeletedAt == null);

            if (!authorExists)
                throw new ApiException(ExceptionError.NotFound, "Utente non trovato");
        }

        var offset = PaginationHelper.GetOffset(page, pageSize);

        // Recuperare i post personali applicando le regole di visibilità.
        var postQuery = _context.Posts.AsNoTracking()
            .Where(p => p.CommunityId == null);

        if (authorUserId.HasValue)
            postQuery = postQuery.Where(p => p.AuthorUserId == authorUserId.Value);

        var query = VisibilityHelper.ApplyVisibilityFilter(
            _context,
            postQuery,
            currentUserId);

        var totalCount = await query.CountAsync();

        var posts = await query
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.PostId)
            .Select(p => new PostResponse
            {
                PostId = p.PostId,
                AuthorUserId = p.AuthorUserId,
                Content = p.Content,
                Username = p.AuthorUser.Username,
                DisplayName = p.AuthorUser.DisplayName,
                AvatarUrl = p.AuthorUser.AvatarUrl,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            })
            .Skip(offset)
            .Take(pageSize)
            .ToListAsync();

        return PaginationHelper.CreateResponse(posts, page, pageSize, totalCount);
    }

    // Recupero di un singolo post personale, rispettando la visibilità dell'autore.
    public async Task<PostResponse> GetPostByIdAsync(int postId, int? currentUserId)
    {
        var query = VisibilityHelper.ApplyVisibilityFilter(
            _context,
            _context.Posts.AsNoTracking().Where(p =>
                p.PostId == postId &&
                p.CommunityId == null),
            currentUserId);

        var post = await query
            .Select(p => new PostResponse
            {
                PostId = p.PostId,
                AuthorUserId = p.AuthorUserId,
                Content = p.Content,
                Username = p.AuthorUser.Username,
                DisplayName = p.AuthorUser.DisplayName,
                AvatarUrl = p.AuthorUser.AvatarUrl,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            })
            .FirstOrDefaultAsync();

        if (post == null)
            throw new ApiException(ExceptionError.NotFound, "Post non trovato");

        return post;
    }

    // Delete post
    public async Task DeletePostAsync(int userId, int postId)
    {
        var existingPost = await _context.Posts.FirstOrDefaultAsync(p =>
            p.PostId == postId &&
            p.DeletedAt == null &&
            p.CommunityId == null &&
            p.AuthorUserId == userId);

        var now = DateTime.UtcNow;

        if (existingPost == null)
        {
            throw new ApiException(ExceptionError.NotFound, "Post non trovato");
        }
        else
        {
            existingPost.DeletedAt = now;
            existingPost.UpdatedAt = now;

            await _context.SaveChangesAsync();
        }
    }
}
