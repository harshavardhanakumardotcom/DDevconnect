namespace DevConnect.Services;

public interface IImageService
{
    Task<string?> SaveAsync(IFormFile? file);
    void Delete(string? relativePath);
}

public class ImageService : IImageService
{
    private static readonly string[] Allowed = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
    private const long MaxBytes = 2 * 1024 * 1024;
    private readonly IWebHostEnvironment _env;

    public ImageService(IWebHostEnvironment env) => _env = env;

    public async Task<string?> SaveAsync(IFormFile? file)
    {
        if (file == null || file.Length == 0) return null;

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!Allowed.Contains(ext) || file.Length > MaxBytes)
            return null; // silently ignored; the controller validates up front

        var folder = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(folder);

        // Random file name: never trust the client-supplied one.
        var name = $"{Guid.NewGuid():N}{ext}";
        await using var stream = File.Create(Path.Combine(folder, name));
        await file.CopyToAsync(stream);
        return $"/uploads/{name}";
    }

    public void Delete(string? relativePath)
    {
        if (string.IsNullOrEmpty(relativePath)) return;
        var full = Path.Combine(_env.WebRootPath, relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(full)) File.Delete(full);
    }

    public static bool IsValid(IFormFile? file, out string? error)
    {
        error = null;
        if (file == null || file.Length == 0) return true;
        if (!Allowed.Contains(Path.GetExtension(file.FileName).ToLowerInvariant()))
        {
            error = "Only JPG, PNG, GIF or WEBP images are allowed.";
            return false;
        }
        if (file.Length > MaxBytes)
        {
            error = "Image must be 2 MB or smaller.";
            return false;
        }
        return true;
    }
}
