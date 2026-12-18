using System.Security.Claims;
using DevConnect.Data;
using DevConnect.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevConnect.Controllers;

[Authorize(Roles = Roles.Admin)]
public class AdminController : Controller
{
    private readonly IAdminService _admin;

    public AdminController(IAdminService admin) => _admin = admin;

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index() => View(await _admin.GetDashboardAsync());

    public async Task<IActionResult> Users() => View(await _admin.GetUsersAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetLocked(string id, bool locked)
    {
        var ok = await _admin.SetLockedAsync(id, locked, CurrentUserId);
        TempData[ok ? "Success" : "Error"] = ok
            ? (locked ? "User blocked." : "User unblocked.")
            : "That action is not allowed for this user.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetAdmin(string id, bool makeAdmin)
    {
        var ok = await _admin.SetAdminAsync(id, makeAdmin, CurrentUserId);
        TempData[ok ? "Success" : "Error"] = ok
            ? (makeAdmin ? "User promoted to admin." : "Admin rights removed.")
            : "That action is not allowed for this user.";
        return RedirectToAction(nameof(Users));
    }

    public async Task<IActionResult> Categories() => View(await _admin.GetCategoriesAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCategory(string name, string? description)
    {
        var error = await _admin.AddCategoryAsync(name ?? "", description);
        TempData[error == null ? "Success" : "Error"] = error ?? "Category added.";
        return RedirectToAction(nameof(Categories));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var error = await _admin.DeleteCategoryAsync(id);
        TempData[error == null ? "Success" : "Error"] = error ?? "Category deleted.";
        return RedirectToAction(nameof(Categories));
    }
}
