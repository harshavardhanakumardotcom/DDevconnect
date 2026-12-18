using System.ComponentModel.DataAnnotations;
using DevConnect.Models;

namespace DevConnect.ViewModels;

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public class PostListItem
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public string? ImagePath { get; set; }
    public string AuthorName { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public int LikeCount { get; set; }
    public int CommentCount { get; set; }
    public int ViewCount { get; set; }
    public List<string> Tags { get; set; } = new();
}

public class PostIndexViewModel
{
    public PagedResult<PostListItem> Posts { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public string? Tag { get; set; }
}

public class PostFormViewModel
{
    public int? Id { get; set; }

    [Required, StringLength(200, MinimumLength = 5)]
    public string Title { get; set; } = "";

    [Required, StringLength(300)]
    [Display(Name = "Short summary")]
    public string Summary { get; set; } = "";

    [Required]
    public string Content { get; set; } = "";

    [Required]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Display(Name = "Tags (comma separated)")]
    public string? Tags { get; set; }

    [Display(Name = "Publish now")]
    public bool IsPublished { get; set; } = true;

    [Display(Name = "Cover image")]
    public IFormFile? Image { get; set; }

    public string? ExistingImagePath { get; set; }
    public List<Category> Categories { get; set; } = new();
}

public class PostDetailsViewModel
{
    public Post Post { get; set; } = null!;
    public int LikeCount { get; set; }
    public bool LikedByMe { get; set; }
    public bool BookmarkedByMe { get; set; }
    public List<Comment> Comments { get; set; } = new();
    public List<string> Tags { get; set; } = new();
}

public class QuestionListItem
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string AuthorName { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public int AnswerCount { get; set; }
    public int LikeCount { get; set; }
    public int ViewCount { get; set; }
    public bool IsResolved { get; set; }
}

public class ForumIndexViewModel
{
    public PagedResult<QuestionListItem> Questions { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public string Filter { get; set; } = "all"; // all | unanswered | resolved
}

public class QuestionFormViewModel
{
    [Required, StringLength(200, MinimumLength = 10)]
    public string Title { get; set; } = "";

    [Required, StringLength(5000, MinimumLength = 20)]
    [Display(Name = "Describe your problem")]
    public string Body { get; set; } = "";

    [Required]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    public List<Category> Categories { get; set; } = new();
}

public class QuestionDetailsViewModel
{
    public Question Question { get; set; } = null!;
    public List<Answer> Answers { get; set; } = new();
    public int LikeCount { get; set; }
    public bool LikedByMe { get; set; }
}

public class ProfileViewModel
{
    public ApplicationUser User { get; set; } = null!;
    public List<PostListItem> Posts { get; set; } = new();
    public List<QuestionListItem> Questions { get; set; } = new();
    public int AnswerCount { get; set; }
    public bool IsMe { get; set; }
}

public class EditProfileViewModel
{
    [Required, StringLength(60)]
    [Display(Name = "Display name")]
    public string DisplayName { get; set; } = "";

    [StringLength(500)]
    public string? Bio { get; set; }
}

public class AdminDashboardViewModel
{
    public int UserCount { get; set; }
    public int PostCount { get; set; }
    public int QuestionCount { get; set; }
    public int CommentCount { get; set; }
    public int AnswerCount { get; set; }
    public List<Post> RecentPosts { get; set; } = new();
    public List<Question> RecentQuestions { get; set; } = new();
}

public class AdminUserRow
{
    public string Id { get; set; } = "";
    public string Email { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public bool IsAdmin { get; set; }
    public bool IsLocked { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class HomeViewModel
{
    public List<PostListItem> Latest { get; set; } = new();
    public List<PostListItem> TrendingPosts { get; set; } = new();
    public List<QuestionListItem> TrendingQuestions { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public List<string> PopularTags { get; set; } = new();
}

public class ErrorViewModel
{
    public string? RequestId { get; set; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}

public class PagerViewModel
{
    public int Page { get; set; }
    public int TotalPages { get; set; }
    public string Action { get; set; } = "Index";
    public string Controller { get; set; } = "";
    public Dictionary<string, string?> Query { get; set; } = new();
}
