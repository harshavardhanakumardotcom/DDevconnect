using DevConnect.Data;
using DevConnect.Models;
using DevConnect.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DevConnect.Services;

public interface IPostService
{
    Task<PagedResult<PostListItem>> GetPagedAsync(string? search, int? categoryId, string? tag, int page, int pageSize);
    Task<List<PostListItem>> GetTrendingAsync(int count);
    Task<List<PostListItem>> GetByAuthorAsync(string authorId, bool includeDrafts);
    Task<List<PostListItem>> GetBookmarksAsync(string userId);
    Task<PostDetailsViewModel?> GetDetailsAsync(int id, string? currentUserId, bool countView);
    Task<Post?> GetForEditAsync(int id);
    Task<int> CreateAsync(PostFormViewModel model, string authorId);
    Task UpdateAsync(Post post, PostFormViewModel model);
    Task DeleteAsync(int id);
    Task AddCommentAsync(int postId, string authorId, string text);
    Task<bool> DeleteCommentAsync(int commentId, string userId, bool isAdmin);
}

public class PostService : IPostService
{
    private readonly ApplicationDbContext _db;
    private readonly IImageService _images;

    public PostService(ApplicationDbContext db, IImageService images)
    {
        _db = db;
        _images = images;
    }

    private static IQueryable<PostListItem> ToListItems(IQueryable<Post> query) =>
        query.Select(p => new PostListItem
        {
            Id = p.Id,
            Title = p.Title,
            Summary = p.Summary ?? "",
            ImagePath = p.ImagePath,
            AuthorName = p.Author!.DisplayName,
            CategoryName = p.Category!.Name,
            CreatedAt = p.CreatedAt,
            LikeCount = p.Likes.Count,
            CommentCount = p.Comments.Count,
            ViewCount = p.ViewCount,
            Tags = p.PostTags.Select(pt => pt.Tag!.Name).ToList()
        });

    public async Task<PagedResult<PostListItem>> GetPagedAsync(string? search, int? categoryId, string? tag, int page, int pageSize)
    {
        var query = _db.Posts.AsNoTracking().Where(p => p.IsPublished);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(p => p.Title.Contains(s) || (p.Summary != null && p.Summary.Contains(s)) || p.Content.Contains(s));
        }
        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);
        if (!string.IsNullOrWhiteSpace(tag))
        {
            var t = tag.Trim().ToLower();
            query = query.Where(p => p.PostTags.Any(pt => pt.Tag!.Name == t));
        }

        var total = await query.CountAsync();
        var items = await ToListItems(query.OrderByDescending(p => p.CreatedAt)
                                           .Skip((page - 1) * pageSize).Take(pageSize)).ToListAsync();

        return new PagedResult<PostListItem> { Items = items, Page = page, PageSize = pageSize, TotalCount = total };
    }

    // Trending = most liked + commented + viewed in the last 30 days.
    public async Task<List<PostListItem>> GetTrendingAsync(int count)
    {
        var since = DateTime.UtcNow.AddDays(-30);
        var query = _db.Posts.AsNoTracking()
            .Where(p => p.IsPublished && p.CreatedAt >= since)
            .OrderByDescending(p => p.Likes.Count * 3 + p.Comments.Count * 2 + p.ViewCount)
            .Take(count);
        return await ToListItems(query).ToListAsync();
    }

    public Task<List<PostListItem>> GetByAuthorAsync(string authorId, bool includeDrafts) =>
        ToListItems(_db.Posts.AsNoTracking()
            .Where(p => p.AuthorId == authorId && (includeDrafts || p.IsPublished))
            .OrderByDescending(p => p.CreatedAt)).ToListAsync();

    public Task<List<PostListItem>> GetBookmarksAsync(string userId) =>
        ToListItems(_db.Bookmarks.AsNoTracking()
            .Where(b => b.UserId == userId && b.Post!.IsPublished)
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => b.Post!)).ToListAsync();

    public async Task<PostDetailsViewModel?> GetDetailsAsync(int id, string? currentUserId, bool countView)
    {
        var post = await _db.Posts
            .Include(p => p.Author).Include(p => p.Category)
            .Include(p => p.PostTags).ThenInclude(pt => pt.Tag)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (post == null) return null;

        if (countView)
        {
            post.ViewCount++;
            await _db.SaveChangesAsync();
        }

        var comments = await _db.Comments.AsNoTracking()
            .Include(c => c.Author).Where(c => c.PostId == id)
            .OrderBy(c => c.CreatedAt).ToListAsync();

        return new PostDetailsViewModel
        {
            Post = post,
            Comments = comments,
            Tags = post.PostTags.Select(pt => pt.Tag!.Name).ToList(),
            LikeCount = await _db.Likes.CountAsync(l => l.PostId == id),
            LikedByMe = currentUserId != null && await _db.Likes.AnyAsync(l => l.PostId == id && l.UserId == currentUserId),
            BookmarkedByMe = currentUserId != null && await _db.Bookmarks.AnyAsync(b => b.PostId == id && b.UserId == currentUserId)
        };
    }

    public Task<Post?> GetForEditAsync(int id) =>
        _db.Posts.Include(p => p.PostTags).ThenInclude(pt => pt.Tag).FirstOrDefaultAsync(p => p.Id == id);

    public async Task<int> CreateAsync(PostFormViewModel model, string authorId)
    {
        var post = new Post
        {
            Title = model.Title.Trim(),
            Summary = model.Summary.Trim(),
            Content = model.Content,
            CategoryId = model.CategoryId,
            IsPublished = model.IsPublished,
            AuthorId = authorId,
            ImagePath = await _images.SaveAsync(model.Image)
        };
        _db.Posts.Add(post);
        await _db.SaveChangesAsync();
        await SetTagsAsync(post, model.Tags);
        return post.Id;
    }

    public async Task UpdateAsync(Post post, PostFormViewModel model)
    {
        post.Title = model.Title.Trim();
        post.Summary = model.Summary.Trim();
        post.Content = model.Content;
        post.CategoryId = model.CategoryId;
        post.IsPublished = model.IsPublished;
        post.UpdatedAt = DateTime.UtcNow;

        if (model.Image is { Length: > 0 })
        {
            _images.Delete(post.ImagePath);
            post.ImagePath = await _images.SaveAsync(model.Image);
        }

        await SetTagsAsync(post, model.Tags);
    }

    public async Task DeleteAsync(int id)
    {
        var post = await _db.Posts.FindAsync(id);
        if (post == null) return;
        _images.Delete(post.ImagePath);
        _db.Posts.Remove(post); // comments, likes, bookmarks and post-tags cascade
        await _db.SaveChangesAsync();
    }

    public async Task AddCommentAsync(int postId, string authorId, string text)
    {
        _db.Comments.Add(new Comment { PostId = postId, AuthorId = authorId, Text = text.Trim() });
        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteCommentAsync(int commentId, string userId, bool isAdmin)
    {
        var comment = await _db.Comments.FindAsync(commentId);
        if (comment == null || (comment.AuthorId != userId && !isAdmin)) return false;
        _db.Comments.Remove(comment);
        await _db.SaveChangesAsync();
        return true;
    }

    // Replaces a post's tags with the comma-separated list, creating tags that do not exist yet.
    private async Task SetTagsAsync(Post post, string? raw)
    {
        var names = (raw ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(t => t.ToLowerInvariant().Replace(' ', '-'))
            .Where(t => t.Length is > 0 and <= 40)
            .Distinct().Take(8).ToList();

        var existingLinks = await _db.PostTags.Where(pt => pt.PostId == post.Id).ToListAsync();
        _db.PostTags.RemoveRange(existingLinks);

        foreach (var name in names)
        {
            var tag = await _db.Tags.FirstOrDefaultAsync(t => t.Name == name);
            if (tag == null)
            {
                tag = new Tag { Name = name };
                _db.Tags.Add(tag);
                await _db.SaveChangesAsync();
            }
            _db.PostTags.Add(new PostTag { PostId = post.Id, TagId = tag.Id });
        }
        await _db.SaveChangesAsync();
    }
}
