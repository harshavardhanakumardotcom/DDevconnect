# DevConnect: Blogging & Mini Forum Platform

*Share ideas. Discuss technology. Connect with developers.*

A hybrid of Medium and Reddit built with **ASP.NET Core 8 MVC + EF Core + SQL Server + ASP.NET Core Identity**.

## Run it (5 minutes)

**Needs:** .NET 8 SDK and SQL Server LocalDB (installed with Visual Studio 2022; or point the connection string at any SQL Server).

1. Open `DevConnect.csproj` in Visual Studio 2022 (or run `cd DevConnect` in a terminal).
2. Press **F5**, or run `dotnet run`.
3. On first start the app **creates the database `DevConnectDb`**, all tables, roles, categories and sample content.
4. Log in as admin: `admin@devconnect.com` / `Admin@123` (change it in `appsettings.json` before deploying anywhere real).

Different SQL Server? Edit `ConnectionStrings:DefaultConnection` in `appsettings.json`.

## Features (mapped to the 5 modules in the plan)

| Module | What works |
|---|---|
| 1. Authentication | Register, login, logout, password hashing, profile page and edit, Admin/User roles |
| 2. Blogging | Create/edit/delete posts, cover image upload, drafts, categories, tags |
| 3. Forum | Ask questions, answer, like, **accept an answer** (asker only), resolved/unanswered filters |
| 4. Search & interaction | Search + category + tag filters with paging, comments, likes (AJAX), bookmarks, trending |
| 5. Admin | Dashboard stats, delete any post/question/comment/answer, block/unblock users, promote/demote admins, manage categories |

## Architecture

```
Browser -> Views (Razor + Bootstrap) -> Controllers -> Services -> EF Core -> SQL Server
```

```
Controllers/   HomeController, PostsController, ForumController,
               InteractionsController (JSON for like/bookmark), ProfileController, AdminController
Services/      PostService, ForumService, InteractionService, AdminService, ImageService
Models/        ApplicationUser, Post, Category, Tag, PostTag, Comment, Like, Bookmark, Question, Answer
ViewModels/    shapes passed to views (+ validation attributes on form models)
Data/          ApplicationDbContext (relationships), DbSeeder (roles, admin, sample data)
Views/         Razor views per controller + Shared partials
wwwroot/       site.css, site.js (AJAX likes/bookmarks), uploads/ (user images)
Program.cs     dependency injection, Identity, middleware pipeline
```

## Database design

`Users` (Identity `AspNetUsers`), `Posts`, `Categories`, `Comments`, `Likes`, `Bookmarks`, `Tags`, `PostTags`, `Questions`, `Answers`.

- User 1-N Posts, Questions, Comments, Answers
- Post 1-N Comments; Question 1-N Answers
- Post N-N Tag through `PostTag` (composite key)
- `Like` points at **either** a Post or a Question

Author foreign keys use `DeleteBehavior.Restrict` because SQL Server rejects multiple cascade paths. Deleting a post or question cascades to its comments, answers, likes and bookmarks.

## Security notes worth explaining in interviews

- Anti-forgery tokens on every POST (AJAX sends the token in a header).
- Ownership checks: only the author or an Admin can edit/delete; only the asker can accept an answer.
- User text is HTML-encoded by Razor (no XSS); uploads are extension/size checked and renamed to a random GUID.
- Open-redirect protection on `returnUrl` (`Url.IsLocalUrl`).

## Next steps / stretch goals

- Switch from `EnsureCreated` to migrations: `dotnet ef migrations add Initial` then `dotnet ef database update` (remove `EnsureCreatedAsync` in `DbSeeder`).
- Add a Web API (`/api/posts`) and a React or Blazor client (Phase "API (Advanced)").
- Email confirmation, "follow a discussion" notifications, markdown rendering, unit tests with xUnit + EF InMemory.
- Deploy to Azure App Service + Azure SQL.

## Status of this build

The code was written and syntax-checked, but **it has not been compiled or run end to end**, because the authoring environment could not reach NuGet. Expect the possibility of small first-build fixes, and please report any compiler error text so it can be corrected quickly.
