using EmployeeLeaveManagementSystem.DTOs;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface ILeaveService
{
    Task<ApplyLeaveResponse> ApplyLeaveAsync(int userId, ApplyLeaveRequest request);
    Task<List<LeaveHistoryResponse>> GetLeaveHistoryAsync(int userId, string role);
    Task<LeaveHistoryResponse> CancelPendingLeaveAsync(int userId, int leaveId, CancelLeaveRequest request);
    Task<List<LeaveBalanceResponse>> GetCurrentLeaveBalanceAsync(int userId);
    Task<List<LeaveHistoryResponse>> GetPendingRequestsForTeamAsync(int managerOrAdminId, string role);
    Task<LeaveHistoryResponse> ApproveLeaveAsync(int leaveId, int approvedBy, string approverRole, LeaveDecisionRequest request);
    Task<LeaveHistoryResponse> RejectLeaveAsync(int leaveId, int rejectedBy, string approverRole, LeaveDecisionRequest request);
}
