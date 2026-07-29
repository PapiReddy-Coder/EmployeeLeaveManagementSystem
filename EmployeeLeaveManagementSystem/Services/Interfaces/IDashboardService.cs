
using EmployeeLeaveManagementSystem.DTOs;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummaryResponse> GetDashboardSummaryAsync(int userId, string role);
}
