using Microsoft.AspNetCore.Http;

namespace CivicPulse.Services.Interfaces;

public record FileUploadResult(
    bool IsSuccess,
    string? RelativeFilePath,
    string? ErrorMessage
);

public interface IFileStorageService
{
    Task<FileUploadResult> SavePhotoAsync(IFormFile file);
    void DeletePhoto(string? relativeFilePath);
}
