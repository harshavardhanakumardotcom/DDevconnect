using System.Security.Claims;
using DevConnect.Data;
using DevConnect.Models;
using DevConnect.Services;
using DevConnect.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevConnect.Controllers;

public class PostsController : Controller
{
    private const int PageSize = 9;
    private readonly IPostService _posts;
    private readonly ApplicationDbContext _db;

    public PostsController(IPostService posts, ApplicationDbContext db)
    {
        _posts = posts;
        _db = db;
    }

    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    // GET /Posts?search=...&categoryId=...&tag=...&page=...
    public async Task<IActionResult> Index(string? search, int? categoryId, string? tag, int page = 1)
    {
        var model = new PostIndexViewModel
        {
            Search = search,
            CategoryId = categoryId,
            Tag = tag,
            Categories = await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(),
            Posts = await _posts.GetPagedAsync(search, categoryId, tag, Math.Max(page, 1), PageSize)
        };
        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        var model = await _posts.GetDetailsAsync(id, CurrentUserId, countView: true);
        if (model == null) return NotFound();

        // Drafts are visible only to their author and admins.
        if (!model.Post.IsPublished && model.Post.AuthorId != CurrentUserId && !User.IsInRole(Roles.Admin))
            return NotFound();

        return View(model);
    }

    [Authorize]
    public async Task<IActionResult> Create()
    {
        return View("Form", new PostFormViewModel { Categories = await LoadCategories() });
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PostFormViewModel model)
    {
        if (!ImageService.IsValid(model.Image, out var imageError))
            ModelState.AddModelError(nameof(model.Image), imageError!);

        if (!ModelState.IsValid)
        {
            model.Categories = await LoadCategories();
            return View("Form", model);
        }

        var id = await _posts.CreateAsync(model, CurrentUserId!);
        TempData["Success"] = model.IsPublished ? "Your post is live!" : "Draft saved.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize]
    public async Task<IActionResult> Edit(int id)
    {
        var post = await _posts.GetForEditAsync(id);
        if (post == null) return NotFound();
        if (!CanModify(post)) return Forbid();

        var model = new PostFormViewModel
        {
            Id = post.Id,
            Title = post.Title,
            Summary = post.Summary ?? "",
            Content = post.Content,
            CategoryId = post.CategoryId,
            IsPublished = post.IsPublished,
            ExistingImagePath = post.ImagePath,
            Tags = string.Join(", ", post.PostTags.Select(pt => pt.Tag!.Name)),
            Categories = await LoadCategories()
        };
        return View("Form", model);
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PostFormViewModel model)
    {
        var post = await _posts.GetForEditAsync(id);
        if (post == null) return NotFound();
        if (!CanModify(post)) return Forbid();

        if (!ImageService.IsValid(model.Image, out var imageError))
            ModelState.AddModelError(nameof(model.Image), imageError!);

        if (!ModelState.IsValid)
        {
            model.Id = id;
            model.ExistingImagePath = post.ImagePath;
            model.Categories = await LoadCategories();
            return View("Form", model);
        }

        await _posts.UpdateAsync(post, model);
        TempData["Success"] = "Post updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string? returnUrl)
    {
        var post = await _db.Posts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (post == null) return NotFound();
        if (!CanModify(post)) return Forbid();

        await _posts.DeleteAsync(id);
        TempData["Success"] = "Post deleted.";

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddComment(int postId, string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > 1000)
        {
            TempData["Error"] = "Comments must be between 1 and 1000 characters.";
            return RedirectToAction(nameof(Details), new { id = postId });
        }
        if (!await _db.Posts.AnyAsync(p => p.Id == postId && p.IsPublished)) return NotFound();

        await _posts.AddCommentAsync(postId, CurrentUserId!, text);
        return RedirectToAction(nameof(Details), new { id = postId });
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteComment(int commentId, int postId)
    {
        await _posts.DeleteCommentAsync(commentId, CurrentUserId!, User.IsInRole(Roles.Admin));
        return RedirectToAction(nameof(Details), new { id = postId });
    }

    private bool CanModify(Post post) => post.AuthorId == CurrentUserId || User.IsInRole(Roles.Admin);

    private Task<List<Category>> LoadCategories() =>
        _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
}
