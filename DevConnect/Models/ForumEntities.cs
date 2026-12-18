using System.ComponentModel.DataAnnotations;

namespace DevConnect.Models;

public class Question
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Body { get; set; } = string.Empty;

    public int ViewCount { get; set; }
    public bool IsResolved { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string AuthorId { get; set; } = string.Empty;
    public ApplicationUser? Author { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public ICollection<Answer> Answers { get; set; } = new List<Answer>();
    public ICollection<Like> Likes { get; set; } = new List<Like>();
}

public class Answer
{
    public int Id { get; set; }

    [Required, StringLength(4000)]
    public string Body { get; set; } = string.Empty;

    public bool IsAccepted { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int QuestionId { get; set; }
    public Question? Question { get; set; }

    public string AuthorId { get; set; } = string.Empty;
    public ApplicationUser? Author { get; set; }
}
