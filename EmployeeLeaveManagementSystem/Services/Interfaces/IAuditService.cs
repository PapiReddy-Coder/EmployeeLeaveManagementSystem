using EmployeeLeaveManagementSystem.DTOs;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface IAuditService
{
    Task LogAsync(AuditCreateRequest request);
    Task<List<AuditLogResponse>> GetAuditLogsAsync(AuditLogFilterRequest filter);
    Task<byte[]> ExportCsvAsync(AuditLogFilterRequest filter);
    Task<byte[]> ExportExcelAsync(AuditLogFilterRequest filter);
}
