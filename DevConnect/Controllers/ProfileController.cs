using System.Security.Claims;
using DevConnect.Data;
using DevConnect.Models;
using DevConnect.Services;
using DevConnect.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevConnect.Controllers;

public class ProfileController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly IPostService _posts;
    private readonly IForumService _forum;
    private readonly ApplicationDbContext _db;

    public ProfileController(UserManager<ApplicationUser> users, IPostService posts, IForumService forum, ApplicationDbContext db)
    {
        _users = users;
        _posts = posts;
        _forum = forum;
        _db = db;
    }

    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    // /Profile  -> my profile (login required);  /Profile/Index/{id} -> any public profile
    public async Task<IActionResult> Index(string? id)
    {
        id ??= CurrentUserId;
        if (id == null) return Challenge();

        var user = await _users.FindByIdAsync(id);
        if (user == null) return NotFound();

        var isMe = id == CurrentUserId;
        var model = new ProfileViewModel
        {
            User = user,
            IsMe = isMe,
            Posts = await _posts.GetByAuthorAsync(id, includeDrafts: isMe),
            Questions = await _forum.GetByAuthorAsync(id),
            AnswerCount = await _db.Answers.CountAsync(a => a.AuthorId == id)
        };
        return View(model);
    }

    [Authorize]
    public async Task<IActionResult> Edit()
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return NotFound();
        return View(new EditProfileViewModel { DisplayName = user.DisplayName, Bio = user.Bio });
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditProfileViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _users.GetUserAsync(User);
        if (user == null) return NotFound();

        user.DisplayName = model.DisplayName.Trim();
        user.Bio = model.Bio?.Trim();
        await _users.UpdateAsync(user);

        TempData["Success"] = "Profile updated.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize]
    public async Task<IActionResult> Bookmarks() =>
        View(await _posts.GetBookmarksAsync(CurrentUserId!));
}
