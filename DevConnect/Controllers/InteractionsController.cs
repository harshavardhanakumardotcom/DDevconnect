using System.Security.Claims;
using DevConnect.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevConnect.Controllers;

/// <summary>JSON endpoints used by the like / bookmark buttons (called with fetch from site.js).</summary>
[Authorize]
[AutoValidateAntiforgeryToken]
public class InteractionsController : Controller
{
    private readonly IInteractionService _interactions;

    public InteractionsController(IInteractionService interactions) => _interactions = interactions;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpPost]
    public async Task<IActionResult> LikePost(int id)
    {
        var (liked, count) = await _interactions.TogglePostLikeAsync(id, UserId);
        return Json(new { liked, count });
    }

    [HttpPost]
    public async Task<IActionResult> LikeQuestion(int id)
    {
        var (liked, count) = await _interactions.ToggleQuestionLikeAsync(id, UserId);
        return Json(new { liked, count });
    }

    [HttpPost]
    public async Task<IActionResult> Bookmark(int id)
    {
        var bookmarked = await _interactions.ToggleBookmarkAsync(id, UserId);
        return Json(new { bookmarked });
    }
}
