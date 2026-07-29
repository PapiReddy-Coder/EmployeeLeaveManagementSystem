using EmployeeLeaveManagementSystem.DTOs;
using Microsoft.AspNetCore.Http;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface ILeaveAttachmentService
{
    Task<IReadOnlyList<LeaveAttachmentResponse>> UploadAsync(int leaveId, IReadOnlyCollection<IFormFile> files, int userId, string role, string userName, string? correlationId, string? ipAddress, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LeaveAttachmentResponse>> GetByLeaveAsync(int leaveId, int userId, string role, CancellationToken cancellationToken = default);
    Task<LeaveAttachmentResponse> GetDetailsAsync(int attachmentId, int userId, string role, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LeaveAttachmentResponse>> GetVersionsAsync(int attachmentId, int userId, string role, CancellationToken cancellationToken = default);
    Task<AttachmentDownloadResult> DownloadAsync(int attachmentId, int userId, string role, string userName, string? correlationId, string? ipAddress, CancellationToken cancellationToken = default);
    Task<LeaveAttachmentResponse> ReplaceAsync(int attachmentId, IFormFile file, int userId, string role, string userName, string? correlationId, string? ipAddress, CancellationToken cancellationToken = default);
    Task DeleteAsync(int attachmentId, int userId, string role, string userName, string? correlationId, string? ipAddress, CancellationToken cancellationToken = default);
}
