using EmployeeLeaveManagementSystem.DTOs;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface ILeavePolicyEngineService
{
    Task<LeavePolicyConfigurationResponse> CreatePolicyAsync(CreateLeavePolicyConfigurationRequest request);
    Task<LeavePolicyConfigurationResponse> UpdatePolicyAsync(int id, UpdateLeavePolicyConfigurationRequest request);
    Task DeletePolicyAsync(int id);
    Task<EffectiveLeavePolicyResponse> GetActivePolicyAsync(int? departmentId, string leaveType);
    Task<LeavePolicyValidationResult> ValidateLeaveRequestAsync(int userId, string leaveType, DateTime fromDate, DateTime toDate);
    Task<decimal> CalculateHolidayAwareWorkingDaysAsync(int? departmentId, DateTime fromDate, DateTime toDate);
}
