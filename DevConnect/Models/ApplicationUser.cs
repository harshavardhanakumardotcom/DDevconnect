using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace DevConnect.Models;

public class ApplicationUser : IdentityUser
{
    [StringLength(60)]
    public string DisplayName { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Bio { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Post> Posts { get; set; } = new List<Post>();
    public ICollection<Question> Questions { get; set; } = new List<Question>();
    public ICollection<Bookmark> Bookmarks { get; set; } = new List<Bookmark>();
}
