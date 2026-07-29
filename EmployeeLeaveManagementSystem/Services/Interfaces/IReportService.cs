using EmployeeLeaveManagementSystem.DTOs;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface IReportService
{
    Task<GeneratedReportResponse> GenerateAsync(GenerateReportRequest request, int? generatedBy, string? generatedByName, string generationMode = "Manual");
    Task<GeneratedReportResponse> RegenerateAsync(long reportId, int generatedBy, string generatedByName);
    Task<PagedReportHistoryResponse> GetHistoryAsync(int pageNumber, int pageSize, string? reportType, string? status);
    Task<GeneratedReportResponse> GetByIdAsync(long reportId);
    Task<ReportDownloadResult> DownloadAsync(long reportId);
    Task DeleteAsync(long reportId, int deletedBy);
    Task<int> DeleteExpiredAsync(int retentionDays, int deletedBy = 0);
}
