using DevConnect.Data;
using DevConnect.Models;
using Microsoft.EntityFrameworkCore;

namespace DevConnect.Services;

public interface IInteractionService
{
    /// <summary>Toggles a like on a post. Returns (liked, newCount).</summary>
    Task<(bool Liked, int Count)> TogglePostLikeAsync(int postId, string userId);
    Task<(bool Liked, int Count)> ToggleQuestionLikeAsync(int questionId, string userId);
    /// <summary>Toggles a bookmark. Returns true when the post is now bookmarked.</summary>
    Task<bool> ToggleBookmarkAsync(int postId, string userId);
}

public class InteractionService : IInteractionService
{
    private readonly ApplicationDbContext _db;

    public InteractionService(ApplicationDbContext db) => _db = db;

    public async Task<(bool Liked, int Count)> TogglePostLikeAsync(int postId, string userId)
    {
        var existing = await _db.Likes.FirstOrDefaultAsync(l => l.PostId == postId && l.UserId == userId);
        bool liked;
        if (existing != null)
        {
            _db.Likes.Remove(existing);
            liked = false;
        }
        else
        {
            _db.Likes.Add(new Like { PostId = postId, UserId = userId });
            liked = true;
        }
        await _db.SaveChangesAsync();
        return (liked, await _db.Likes.CountAsync(l => l.PostId == postId));
    }

    public async Task<(bool Liked, int Count)> ToggleQuestionLikeAsync(int questionId, string userId)
    {
        var existing = await _db.Likes.FirstOrDefaultAsync(l => l.QuestionId == questionId && l.UserId == userId);
        bool liked;
        if (existing != null)
        {
            _db.Likes.Remove(existing);
            liked = false;
        }
        else
        {
            _db.Likes.Add(new Like { QuestionId = questionId, UserId = userId });
            liked = true;
        }
        await _db.SaveChangesAsync();
        return (liked, await _db.Likes.CountAsync(l => l.QuestionId == questionId));
    }

    public async Task<bool> ToggleBookmarkAsync(int postId, string userId)
    {
        var existing = await _db.Bookmarks.FirstOrDefaultAsync(b => b.PostId == postId && b.UserId == userId);
        if (existing != null)
        {
            _db.Bookmarks.Remove(existing);
            await _db.SaveChangesAsync();
            return false;
        }
        _db.Bookmarks.Add(new Bookmark { PostId = postId, UserId = userId });
        await _db.SaveChangesAsync();
        return true;
    }
}
