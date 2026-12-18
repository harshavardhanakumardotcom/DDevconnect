using System.Diagnostics;
using DevConnect.Data;
using DevConnect.Services;
using DevConnect.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevConnect.Controllers;

public class HomeController : Controller
{
    private readonly IPostService _posts;
    private readonly IForumService _forum;
    private readonly ApplicationDbContext _db;

    public HomeController(IPostService posts, IForumService forum, ApplicationDbContext db)
    {
        _posts = posts;
        _forum = forum;
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var model = new HomeViewModel
        {
            Latest = (await _posts.GetPagedAsync(null, null, null, 1, 6)).Items,
            TrendingPosts = await _posts.GetTrendingAsync(5),
            TrendingQuestions = await _forum.GetTrendingAsync(5),
            Categories = await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(),
            PopularTags = await _db.Tags.AsNoTracking()
                .OrderByDescending(t => t.PostTags.Count).Select(t => t.Name).Take(12).ToListAsync()
        };
        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
