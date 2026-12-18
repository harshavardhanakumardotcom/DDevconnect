using DevConnect.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DevConnect.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Post> Posts => Set<Post>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<PostTag> PostTags => Set<PostTag>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Like> Likes => Set<Like>();
    public DbSet<Bookmark> Bookmarks => Set<Bookmark>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<Answer> Answers => Set<Answer>();

    // The built-in Identity Register page knows nothing about DisplayName,
    // so new users get a friendly default taken from their e-mail address.
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<ApplicationUser>().Where(e => e.State == EntityState.Added))
        {
            if (string.IsNullOrWhiteSpace(entry.Entity.DisplayName))
            {
                var email = entry.Entity.Email ?? entry.Entity.UserName ?? "developer";
                entry.Entity.DisplayName = email.Split('@')[0];
            }
        }
        return base.SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Composite key for the Post <-> Tag join table.
        builder.Entity<PostTag>().HasKey(pt => new { pt.PostId, pt.TagId });
        builder.Entity<PostTag>()
            .HasOne(pt => pt.Post).WithMany(p => p.PostTags).HasForeignKey(pt => pt.PostId);
        builder.Entity<PostTag>()
            .HasOne(pt => pt.Tag).WithMany(t => t.PostTags).HasForeignKey(pt => pt.TagId);

        builder.Entity<Tag>().HasIndex(t => t.Name).IsUnique();
        builder.Entity<Category>().HasIndex(c => c.Name).IsUnique();

        // SQL Server rejects multiple cascade paths, so author relations are restricted
        // and the services delete dependent rows explicitly where needed.
        builder.Entity<Post>()
            .HasOne(p => p.Author).WithMany(u => u.Posts)
            .HasForeignKey(p => p.AuthorId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Post>()
            .HasOne(p => p.Category).WithMany(c => c.Posts)
            .HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Comment>()
            .HasOne(c => c.Post).WithMany(p => p.Comments)
            .HasForeignKey(c => c.PostId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<Comment>()
            .HasOne(c => c.Author).WithMany()
            .HasForeignKey(c => c.AuthorId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Question>()
            .HasOne(q => q.Author).WithMany(u => u.Questions)
            .HasForeignKey(q => q.AuthorId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Question>()
            .HasOne(q => q.Category).WithMany(c => c.Questions)
            .HasForeignKey(q => q.CategoryId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Answer>()
            .HasOne(a => a.Question).WithMany(q => q.Answers)
            .HasForeignKey(a => a.QuestionId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<Answer>()
            .HasOne(a => a.Author).WithMany()
            .HasForeignKey(a => a.AuthorId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Like>()
            .HasOne(l => l.User).WithMany()
            .HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Like>()
            .HasOne(l => l.Post).WithMany(p => p.Likes)
            .HasForeignKey(l => l.PostId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<Like>()
            .HasOne(l => l.Question).WithMany(q => q.Likes)
            .HasForeignKey(l => l.QuestionId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Bookmark>()
            .HasOne(b => b.User).WithMany(u => u.Bookmarks)
            .HasForeignKey(b => b.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Bookmark>()
            .HasOne(b => b.Post).WithMany(p => p.Bookmarks)
            .HasForeignKey(b => b.PostId).OnDelete(DeleteBehavior.Cascade);
    }
}
