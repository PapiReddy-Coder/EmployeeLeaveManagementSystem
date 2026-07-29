using EmployeeLeaveManagementSystem.DTOs;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface IReportingDashboardService
{
    Task<AdminDashboardResponse> GetAdminDashboardAsync(DateTime? fromDate, DateTime? toDate);
    Task<ManagerDashboardResponse> GetManagerDashboardAsync(int managerId);
    Task<EmployeeDashboardResponse> GetEmployeeDashboardAsync(int employeeId);
}
