using DevConnect.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DevConnect.Data;

public static class Roles
{
    public const string Admin = "Admin";
    public const string User = "User";
}

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var config = services.GetRequiredService<IConfiguration>();

        // Creates the database and every table if they do not exist yet.
        // (Switch to migrations later: `dotnet ef migrations add Initial` + `dotnet ef database update`.)
        await db.Database.EnsureCreatedAsync();

        foreach (var role in new[] { Roles.Admin, Roles.User })
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));

        var adminEmail = config["Seed:AdminEmail"] ?? "admin@devconnect.com";
        var adminPassword = config["Seed:AdminPassword"] ?? "Admin@123";
        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                DisplayName = "DevConnect Admin",
                Bio = "Keeping the community friendly and useful."
            };
            var created = await userManager.CreateAsync(admin, adminPassword);
            if (created.Succeeded) await userManager.AddToRoleAsync(admin, Roles.Admin);
        }

        if (!await db.Categories.AnyAsync())
        {
            db.Categories.AddRange(
                new Category { Name = "C# & .NET", Description = "Language features, ASP.NET Core, EF Core" },
                new Category { Name = "Web Development", Description = "HTML, CSS, JavaScript and frameworks" },
                new Category { Name = "Databases", Description = "SQL Server, queries, design" },
                new Category { Name = "Career & Placements", Description = "Interviews, resumes, campus drives" },
                new Category { Name = "DevOps & Tools", Description = "Git, CI/CD, deployment" });
            await db.SaveChangesAsync();
        }

        if (!await db.Posts.AnyAsync() && admin != null)
        {
            var dotnet = await db.Categories.FirstAsync(c => c.Name == "C# & .NET");
            var career = await db.Categories.FirstAsync(c => c.Name == "Career & Placements");
            var dbCat = await db.Categories.FirstAsync(c => c.Name == "Databases");

            var tagNames = new[] { "csharp", "aspnet-core", "mvc", "placements", "sql", "efcore" };
            var tags = tagNames.Select(n => new Tag { Name = n }).ToList();
            db.Tags.AddRange(tags);
            await db.SaveChangesAsync();
            Tag T(string n) => tags.First(t => t.Name == n);

            var p1 = new Post
            {
                Title = "How an ASP.NET Core MVC request really flows",
                Summary = "From the browser to the database and back: routing, controllers, services and views.",
                Content = "When a browser sends a request, ASP.NET Core's middleware pipeline runs first (static files, authentication, authorization).\n\nRouting then maps the URL to a controller action. The controller stays thin: it validates input and calls a service.\n\nThe service holds business logic and talks to the database through Entity Framework Core. The controller finally picks a view and passes it a view model.\n\nKeeping each layer focused makes the app testable and easy to change.",
                AuthorId = admin.Id,
                CategoryId = dotnet.Id,
                ViewCount = 24
            };
            var p2 = new Post
            {
                Title = "Preparing for a .NET placement drive: a 4-week plan",
                Summary = "A practical checklist covering C# fundamentals, SQL, MVC and a portfolio project.",
                Content = "Week 1: OOP, collections, LINQ and exception handling in C#.\n\nWeek 2: SQL joins, indexes and normalisation; practise on a small schema.\n\nWeek 3: ASP.NET Core MVC, EF Core and authentication.\n\nWeek 4: finish a portfolio project, push it to GitHub and rehearse explaining every layer out loud.",
                AuthorId = admin.Id,
                CategoryId = career.Id,
                ViewCount = 51
            };
            var p3 = new Post
            {
                Title = "EF Core relationships in plain English",
                Summary = "One-to-many and many-to-many mappings, with the Post/Tag example from this very app.",
                Content = "A user has many posts: that is one-to-many, configured with a foreign key (AuthorId).\n\nA post has many tags and a tag belongs to many posts: that is many-to-many, modelled with a join entity (PostTag) that has a composite key.\n\nAlways think about delete behaviour: SQL Server blocks multiple cascade paths, so some relationships must be Restrict.",
                AuthorId = admin.Id,
                CategoryId = dbCat.Id,
                ViewCount = 12
            };
            db.Posts.AddRange(p1, p2, p3);
            await db.SaveChangesAsync();

            db.PostTags.AddRange(
                new PostTag { PostId = p1.Id, TagId = T("aspnet-core").Id },
                new PostTag { PostId = p1.Id, TagId = T("mvc").Id },
                new PostTag { PostId = p2.Id, TagId = T("placements").Id },
                new PostTag { PostId = p2.Id, TagId = T("csharp").Id },
                new PostTag { PostId = p3.Id, TagId = T("efcore").Id },
                new PostTag { PostId = p3.Id, TagId = T("sql").Id });

            var q = new Question
            {
                Title = "What is the difference between ViewBag, ViewData and TempData?",
                Body = "I keep seeing all three in MVC tutorials. When should I use each one, and when should I use a view model instead?",
                AuthorId = admin.Id,
                CategoryId = dotnet.Id,
                ViewCount = 9
            };
            db.Questions.Add(q);
            await db.SaveChangesAsync();

            db.Answers.Add(new Answer
            {
                QuestionId = q.Id,
                AuthorId = admin.Id,
                Body = "ViewData is a dictionary and ViewBag is a dynamic wrapper over it; both only live for the current request. TempData survives one redirect, which makes it ideal for flash messages. For real page data, prefer a strongly typed view model."
            });
            await db.SaveChangesAsync();
        }
    }
}
