using Microsoft.AspNetCore.Http;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface IFileStorageService
{
    Task<(string StoredFileName, string RelativePath)> SaveAsync(IFormFile file, int leaveId, CancellationToken cancellationToken = default);
    Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string relativePath, CancellationToken cancellationToken = default);
}
