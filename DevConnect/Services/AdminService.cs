using DevConnect.Data;
using DevConnect.Models;
using DevConnect.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DevConnect.Services;

public interface IAdminService
{
    Task<AdminDashboardViewModel> GetDashboardAsync();
    Task<List<AdminUserRow>> GetUsersAsync();
    Task<bool> SetLockedAsync(string userId, bool locked, string currentAdminId);
    Task<bool> SetAdminAsync(string userId, bool makeAdmin, string currentAdminId);
    Task<List<(Category Category, int PostCount, int QuestionCount)>> GetCategoriesAsync();
    Task<string?> AddCategoryAsync(string name, string? description);
    Task<string?> DeleteCategoryAsync(int id);
}

public class AdminService : IAdminService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public AdminService(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    public async Task<AdminDashboardViewModel> GetDashboardAsync() => new()
    {
        UserCount = await _db.Users.CountAsync(),
        PostCount = await _db.Posts.CountAsync(),
        QuestionCount = await _db.Questions.CountAsync(),
        CommentCount = await _db.Comments.CountAsync(),
        AnswerCount = await _db.Answers.CountAsync(),
        RecentPosts = await _db.Posts.AsNoTracking().Include(p => p.Author)
            .OrderByDescending(p => p.CreatedAt).Take(8).ToListAsync(),
        RecentQuestions = await _db.Questions.AsNoTracking().Include(q => q.Author)
            .OrderByDescending(q => q.CreatedAt).Take(8).ToListAsync()
    };

    public async Task<List<AdminUserRow>> GetUsersAsync()
    {
        var users = await _db.Users.AsNoTracking().OrderByDescending(u => u.CreatedAt).ToListAsync();
        var adminIds = (await _users.GetUsersInRoleAsync(Roles.Admin)).Select(u => u.Id).ToHashSet();

        return users.Select(u => new AdminUserRow
        {
            Id = u.Id,
            Email = u.Email ?? "",
            DisplayName = u.DisplayName,
            CreatedAt = u.CreatedAt,
            IsAdmin = adminIds.Contains(u.Id),
            IsLocked = u.LockoutEnd.HasValue && u.LockoutEnd > DateTimeOffset.UtcNow
        }).ToList();
    }

    public async Task<bool> SetLockedAsync(string userId, bool locked, string currentAdminId)
    {
        if (userId == currentAdminId) return false; // never lock yourself out
        var user = await _users.FindByIdAsync(userId);
        if (user == null) return false;

        await _users.SetLockoutEnabledAsync(user, true);
        await _users.SetLockoutEndDateAsync(user, locked ? DateTimeOffset.UtcNow.AddYears(100) : null);
        return true;
    }

    public async Task<bool> SetAdminAsync(string userId, bool makeAdmin, string currentAdminId)
    {
        if (userId == currentAdminId) return false; // never demote yourself
        var user = await _users.FindByIdAsync(userId);
        if (user == null) return false;

        var result = makeAdmin
            ? await _users.AddToRoleAsync(user, Roles.Admin)
            : await _users.RemoveFromRoleAsync(user, Roles.Admin);
        return result.Succeeded;
    }

    public async Task<List<(Category Category, int PostCount, int QuestionCount)>> GetCategoriesAsync()
    {
        var rows = await _db.Categories.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new { Category = c, Posts = c.Posts.Count, Questions = c.Questions.Count })
            .ToListAsync();
        return rows.Select(r => (r.Category, r.Posts, r.Questions)).ToList();
    }

    public async Task<string?> AddCategoryAsync(string name, string? description)
    {
        name = name.Trim();
        if (name.Length == 0 || name.Length > 50) return "Category name must be 1-50 characters.";
        if (await _db.Categories.AnyAsync(c => c.Name == name)) return "That category already exists.";

        _db.Categories.Add(new Category { Name = name, Description = description?.Trim() });
        await _db.SaveChangesAsync();
        return null;
    }

    public async Task<string?> DeleteCategoryAsync(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category == null) return "Category not found.";
        if (await _db.Posts.AnyAsync(p => p.CategoryId == id) || await _db.Questions.AnyAsync(q => q.CategoryId == id))
            return "Move or delete the posts and questions in this category first.";

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
        return null;
    }
}
