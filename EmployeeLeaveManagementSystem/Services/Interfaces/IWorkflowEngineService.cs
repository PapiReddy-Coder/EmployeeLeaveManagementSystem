using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface IWorkflowEngineService
{
    Task<WorkflowConfigurationResponse> CreateWorkflowAsync(CreateWorkflowConfigurationRequest request);
    Task<WorkflowConfigurationResponse> UpdateWorkflowAsync(int id, CreateWorkflowConfigurationRequest request);
    Task DeleteWorkflowAsync(int id);
    Task<WorkflowConfiguration?> GetActiveWorkflowEntityAsync(int? departmentId, string leaveType);
    Task<WorkflowConfigurationResponse?> GetActiveWorkflowAsync(int? departmentId, string leaveType);
    Task<List<LeaveApprovalStep>> CreateApprovalStepsAsync(LeaveRequest leaveRequest);
    Task<bool> ProcessApprovalAsync(int leaveId, int approverId, string remarks);
    Task RejectAsync(int leaveId, int approverId, string remarks);
    Task<WorkflowProgressResponse> GetProgressAsync(int leaveId);
}
