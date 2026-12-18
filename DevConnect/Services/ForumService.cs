using DevConnect.Data;
using DevConnect.Models;
using DevConnect.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DevConnect.Services;

public interface IForumService
{
    Task<PagedResult<QuestionListItem>> GetPagedAsync(string? search, int? categoryId, string filter, int page, int pageSize);
    Task<List<QuestionListItem>> GetTrendingAsync(int count);
    Task<List<QuestionListItem>> GetByAuthorAsync(string authorId);
    Task<QuestionDetailsViewModel?> GetDetailsAsync(int id, string? currentUserId, bool countView);
    Task<int> CreateQuestionAsync(QuestionFormViewModel model, string authorId);
    Task DeleteQuestionAsync(int id);
    Task<Question?> FindQuestionAsync(int id);
    Task AddAnswerAsync(int questionId, string authorId, string body);
    Task<bool> DeleteAnswerAsync(int answerId, string userId, bool isAdmin);
    Task<bool> AcceptAnswerAsync(int answerId, string userId);
}

public class ForumService : IForumService
{
    private readonly ApplicationDbContext _db;

    public ForumService(ApplicationDbContext db) => _db = db;

    private static IQueryable<QuestionListItem> ToListItems(IQueryable<Question> query) =>
        query.Select(q => new QuestionListItem
        {
            Id = q.Id,
            Title = q.Title,
            AuthorName = q.Author!.DisplayName,
            CategoryName = q.Category!.Name,
            CreatedAt = q.CreatedAt,
            AnswerCount = q.Answers.Count,
            LikeCount = q.Likes.Count,
            ViewCount = q.ViewCount,
            IsResolved = q.IsResolved
        });

    public async Task<PagedResult<QuestionListItem>> GetPagedAsync(string? search, int? categoryId, string filter, int page, int pageSize)
    {
        var query = _db.Questions.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(q => q.Title.Contains(s) || q.Body.Contains(s));
        }
        if (categoryId.HasValue)
            query = query.Where(q => q.CategoryId == categoryId.Value);

        query = filter switch
        {
            "unanswered" => query.Where(q => !q.Answers.Any()),
            "resolved" => query.Where(q => q.IsResolved),
            _ => query
        };

        var total = await query.CountAsync();
        var items = await ToListItems(query.OrderByDescending(q => q.CreatedAt)
                                           .Skip((page - 1) * pageSize).Take(pageSize)).ToListAsync();

        return new PagedResult<QuestionListItem> { Items = items, Page = page, PageSize = pageSize, TotalCount = total };
    }

    public Task<List<QuestionListItem>> GetTrendingAsync(int count) =>
        ToListItems(_db.Questions.AsNoTracking()
            .OrderByDescending(q => q.Answers.Count * 3 + q.Likes.Count * 2 + q.ViewCount)
            .Take(count)).ToListAsync();

    public Task<List<QuestionListItem>> GetByAuthorAsync(string authorId) =>
        ToListItems(_db.Questions.AsNoTracking()
            .Where(q => q.AuthorId == authorId).OrderByDescending(q => q.CreatedAt)).ToListAsync();

    public async Task<QuestionDetailsViewModel?> GetDetailsAsync(int id, string? currentUserId, bool countView)
    {
        var question = await _db.Questions
            .Include(q => q.Author).Include(q => q.Category)
            .FirstOrDefaultAsync(q => q.Id == id);
        if (question == null) return null;

        if (countView)
        {
            question.ViewCount++;
            await _db.SaveChangesAsync();
        }

        // Accepted answer first, then oldest first.
        var answers = await _db.Answers.AsNoTracking()
            .Include(a => a.Author).Where(a => a.QuestionId == id)
            .OrderByDescending(a => a.IsAccepted).ThenBy(a => a.CreatedAt).ToListAsync();

        return new QuestionDetailsViewModel
        {
            Question = question,
            Answers = answers,
            LikeCount = await _db.Likes.CountAsync(l => l.QuestionId == id),
            LikedByMe = currentUserId != null && await _db.Likes.AnyAsync(l => l.QuestionId == id && l.UserId == currentUserId)
        };
    }

    public Task<Question?> FindQuestionAsync(int id) => _db.Questions.FirstOrDefaultAsync(q => q.Id == id);

    public async Task<int> CreateQuestionAsync(QuestionFormViewModel model, string authorId)
    {
        var q = new Question
        {
            Title = model.Title.Trim(),
            Body = model.Body.Trim(),
            CategoryId = model.CategoryId,
            AuthorId = authorId
        };
        _db.Questions.Add(q);
        await _db.SaveChangesAsync();
        return q.Id;
    }

    public async Task DeleteQuestionAsync(int id)
    {
        var q = await _db.Questions.FindAsync(id);
        if (q == null) return;
        _db.Questions.Remove(q); // answers and likes cascade
        await _db.SaveChangesAsync();
    }

    public async Task AddAnswerAsync(int questionId, string authorId, string body)
    {
        _db.Answers.Add(new Answer { QuestionId = questionId, AuthorId = authorId, Body = body.Trim() });
        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAnswerAsync(int answerId, string userId, bool isAdmin)
    {
        var answer = await _db.Answers.Include(a => a.Question).FirstOrDefaultAsync(a => a.Id == answerId);
        if (answer == null || (answer.AuthorId != userId && !isAdmin)) return false;

        _db.Answers.Remove(answer);
        if (answer.IsAccepted && answer.Question != null) answer.Question.IsResolved = false;
        await _db.SaveChangesAsync();
        return true;
    }

    // Only the question's author may accept; accepting a new answer replaces the old one.
    public async Task<bool> AcceptAnswerAsync(int answerId, string userId)
    {
        var answer = await _db.Answers.Include(a => a.Question).FirstOrDefaultAsync(a => a.Id == answerId);
        if (answer?.Question == null || answer.Question.AuthorId != userId) return false;

        var siblings = await _db.Answers.Where(a => a.QuestionId == answer.QuestionId).ToListAsync();
        var wasAccepted = answer.IsAccepted;
        foreach (var a in siblings) a.IsAccepted = false;

        answer.IsAccepted = !wasAccepted; // clicking again un-accepts
        answer.Question.IsResolved = answer.IsAccepted;
        await _db.SaveChangesAsync();
        return true;
    }
}
