using EmployeeLeaveManagementSystem.DTOs;
using Microsoft.AspNetCore.Http;
namespace EmployeeLeaveManagementSystem.Services.Interfaces;
public interface IEmployeeSelfServiceService
{
    Task<EmployeeProfileResponse> GetProfileAsync(int userId);
    Task<EmployeeProfileResponse> UpdatePersonalInformationAsync(int userId, UpdatePersonalInformationRequest request, string? ipAddress);
    Task<EmployeeProfileResponse> UpdateContactInformationAsync(int userId, UpdateContactInformationRequest request, string? ipAddress);
    Task<ProfilePictureResponse> UploadProfilePictureAsync(int userId, IFormFile file);
    Task<(Stream Stream, string ContentType, string FileName)> GetProfilePictureAsync(int userId, CancellationToken cancellationToken = default);
    Task<EmploymentDetailsResponse> GetEmploymentDetailsAsync(int userId);
    Task<SelfServiceDashboardResponse> GetDashboardAsync(int userId, string role);
    Task ChangePasswordAsync(int userId, ChangePasswordRequest request, string? ipAddress);
    Task<EmployeeProfileSettingsResponse> GetProfileSettingsAsync(int userId);
    Task<EmployeeProfileSettingsResponse> UpdateProfileSettingsAsync(int userId, UpdateEmployeeProfileSettingsRequest request, string? ipAddress);
    Task<List<LoginHistoryResponse>> GetLoginHistoryAsync(int userId, int pageNumber, int pageSize);
    Task<SelfServiceLeaveHistoryResponse> SearchLeaveHistoryAsync(int userId, LeaveHistorySearchRequest request);
    Task<byte[]> ExportLeaveHistoryCsvAsync(int userId, LeaveHistorySearchRequest request, string? ipAddress);
    Task<byte[]> ExportLeaveHistoryExcelAsync(int userId, LeaveHistorySearchRequest request, string? ipAddress);
}
