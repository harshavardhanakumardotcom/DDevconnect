using System.ComponentModel.DataAnnotations;

namespace DevConnect.Models;

public class Category
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Description { get; set; }

    public ICollection<Post> Posts { get; set; } = new List<Post>();
    public ICollection<Question> Questions { get; set; } = new List<Question>();
}

public class Tag
{
    public int Id { get; set; }

    [Required, StringLength(40)]
    public string Name { get; set; } = string.Empty;

    public ICollection<PostTag> PostTags { get; set; } = new List<PostTag>();
}

public class Post
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Summary { get; set; }

    public string? ImagePath { get; set; }

    public bool IsPublished { get; set; } = true;
    public int ViewCount { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public string AuthorId { get; set; } = string.Empty;
    public ApplicationUser? Author { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public ICollection<Like> Likes { get; set; } = new List<Like>();
    public ICollection<Bookmark> Bookmarks { get; set; } = new List<Bookmark>();
    public ICollection<PostTag> PostTags { get; set; } = new List<PostTag>();
}

// Many-to-many join between Post and Tag.
public class PostTag
{
    public int PostId { get; set; }
    public Post? Post { get; set; }

    public int TagId { get; set; }
    public Tag? Tag { get; set; }
}

public class Comment
{
    public int Id { get; set; }

    [Required, StringLength(1000)]
    public string Text { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int PostId { get; set; }
    public Post? Post { get; set; }

    public string AuthorId { get; set; } = string.Empty;
    public ApplicationUser? Author { get; set; }
}

// A like targets either a Post or a Question (exactly one is set).
public class Like
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public int? PostId { get; set; }
    public Post? Post { get; set; }

    public int? QuestionId { get; set; }
    public Question? Question { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Bookmark
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public int PostId { get; set; }
    public Post? Post { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
