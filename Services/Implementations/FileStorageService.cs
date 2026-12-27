using CivicPulse.Services.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace CivicPulse.Services.Implementations;

public class FileStorageService : IFileStorageService
{
    private readonly IWebHostEnvironment _environment;
    private const long MaxFileSize = 5 * 1024 * 1024; // 5MB
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    public FileStorageService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<FileUploadResult> SavePhotoAsync(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return new FileUploadResult(false, null, "No file uploaded.");
        }

        if (file.Length > MaxFileSize)
        {
            return new FileUploadResult(false, null, "File size exceeds the 5MB limit.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            return new FileUploadResult(false, null, "Invalid format. Only JPG, PNG, and WebP images are permitted.");
        }

        try
        {
            var webRoot = _environment.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploadsFolder = Path.Combine(webRoot, "uploads", "issues");

            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            var safeFileName = $"issue_{Guid.NewGuid():N}{extension}";
            var physicalPath = Path.Combine(uploadsFolder, safeFileName);

            using (var stream = new FileStream(physicalPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var relativePath = $"/uploads/issues/{safeFileName}";
            return new FileUploadResult(true, relativePath, null);
        }
        catch (Exception ex)
        {
            return new FileUploadResult(false, null, $"Failed to save photo: {ex.Message}");
        }
    }

    public void DeletePhoto(string? relativeFilePath)
    {
        if (string.IsNullOrWhiteSpace(relativeFilePath)) return;

        try
        {
            var webRoot = _environment.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var cleanPath = relativeFilePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var physicalPath = Path.Combine(webRoot, cleanPath);

            if (File.Exists(physicalPath))
            {
                File.Delete(physicalPath);
            }
        }
        catch
        {
            // Silently ignore cleanup failures
        }
    }
}
