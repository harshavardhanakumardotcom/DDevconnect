using System.Security.Claims;
using DevConnect.Data;
using DevConnect.Models;
using DevConnect.Services;
using DevConnect.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevConnect.Controllers;

public class ForumController : Controller
{
    private const int PageSize = 12;
    private readonly IForumService _forum;
    private readonly ApplicationDbContext _db;

    public ForumController(IForumService forum, ApplicationDbContext db)
    {
        _forum = forum;
        _db = db;
    }

    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    public async Task<IActionResult> Index(string? search, int? categoryId, string filter = "all", int page = 1)
    {
        var model = new ForumIndexViewModel
        {
            Search = search,
            CategoryId = categoryId,
            Filter = filter,
            Categories = await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(),
            Questions = await _forum.GetPagedAsync(search, categoryId, filter, Math.Max(page, 1), PageSize)
        };
        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        var model = await _forum.GetDetailsAsync(id, CurrentUserId, countView: true);
        return model == null ? NotFound() : View(model);
    }

    [Authorize]
    public async Task<IActionResult> Ask() =>
        View(new QuestionFormViewModel { Categories = await LoadCategories() });

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ask(QuestionFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Categories = await LoadCategories();
            return View(model);
        }

        var id = await _forum.CreateQuestionAsync(model, CurrentUserId!);
        TempData["Success"] = "Question posted. Good luck!";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var question = await _forum.FindQuestionAsync(id);
        if (question == null) return NotFound();
        if (question.AuthorId != CurrentUserId && !User.IsInRole(Roles.Admin)) return Forbid();

        await _forum.DeleteQuestionAsync(id);
        TempData["Success"] = "Question deleted.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Answer(int questionId, string body)
    {
        if (string.IsNullOrWhiteSpace(body) || body.Length < 10 || body.Length > 4000)
        {
            TempData["Error"] = "Answers must be between 10 and 4000 characters.";
            return RedirectToAction(nameof(Details), new { id = questionId });
        }
        if (await _forum.FindQuestionAsync(questionId) == null) return NotFound();

        await _forum.AddAnswerAsync(questionId, CurrentUserId!, body);
        TempData["Success"] = "Answer posted.";
        return RedirectToAction(nameof(Details), new { id = questionId });
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int answerId, int questionId)
    {
        if (!await _forum.AcceptAnswerAsync(answerId, CurrentUserId!)) return Forbid();
        return RedirectToAction(nameof(Details), new { id = questionId });
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAnswer(int answerId, int questionId)
    {
        await _forum.DeleteAnswerAsync(answerId, CurrentUserId!, User.IsInRole(Roles.Admin));
        return RedirectToAction(nameof(Details), new { id = questionId });
    }

    private Task<List<Category>> LoadCategories() =>
        _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
}
