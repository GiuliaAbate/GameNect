using GameNect.Api.Context;
using GameNect.Api.Entities;
using GameNect.Api.Models.Enums;

namespace GameNect.Api.Helpers;

public class VisibilityHelper
{
    public static IQueryable<Post> ApplyVisibilityFilter(
        GameNectDbContext context,
        IQueryable<Post> query,
        int? currentUserId)
    {
        return query.Where(p =>
            p.DeletedAt == null &&
            p.AuthorUser.DeletedAt == null &&
            (
                !p.AuthorUser.IsPrivate ||
                (currentUserId.HasValue &&
                 p.AuthorUserId == currentUserId.Value) ||
                (currentUserId.HasValue &&
                 context.Follows.Any(f =>
                     f.FollowerUserId == currentUserId.Value &&
                     f.FollowedUserId == p.AuthorUserId &&
                     f.Status == (byte)FollowStatus.Accepted &&
                     f.DeletedAt == null))
            ));
    }
}