using Microsoft.AspNetCore.Http;
namespace EmployeeLeaveManagementSystem.Services.Interfaces;
public interface IProfilePictureStorageService
{
    Task<(string StoredFileName, string RelativePath)> SaveAsync(IFormFile file, int userId, CancellationToken cancellationToken = default);
    Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default);
    Task DeleteAsync(string? relativePath, CancellationToken cancellationToken = default);
}
