namespace EmployeeLeaveManagementSystem.DTOs;

public class LeavePolicyRuleRequest
{
    public string LeaveType { get; set; } = string.Empty;
    public string LeaveTypeName { get; set; } = string.Empty;
    public decimal? MaxLeaveDaysPerYear { get; set; }
    public decimal? MaxConsecutiveDaysPerRequest { get; set; }
    public int? MinimumNoticeDays { get; set; }
    public bool? CarryForwardAllowed { get; set; }
    public decimal? CarryForwardCapDays { get; set; }
}

public class CreateLeavePolicyConfigurationRequest
{
    public string PolicyName { get; set; } = string.Empty;
    public string ScopeType { get; set; } = "Organization";
    public int? DepartmentId { get; set; }
    public List<LeavePolicyRuleRequest> Rules { get; set; } = new();
}

public class UpdateLeavePolicyConfigurationRequest : CreateLeavePolicyConfigurationRequest
{
}

public class LeavePolicyRuleResponse
{
    public int LeavePolicyRuleId { get; set; }
    public string LeaveType { get; set; } = string.Empty;
    public string LeaveTypeName { get; set; } = string.Empty;
    public decimal? MaxLeaveDaysPerYear { get; set; }
    public decimal? MaxConsecutiveDaysPerRequest { get; set; }
    public int? MinimumNoticeDays { get; set; }
    public bool? CarryForwardAllowed { get; set; }
    public decimal? CarryForwardCapDays { get; set; }
    public bool IsActive { get; set; }
}

public class LeavePolicyConfigurationResponse
{
    public int LeavePolicyConfigurationId { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public string ScopeType { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public bool IsActive { get; set; }
    public List<LeavePolicyRuleResponse> Rules { get; set; } = new();
}

public class EffectiveLeavePolicyResponse
{
    public string ScopeUsed { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public string LeaveType { get; set; } = string.Empty;
    public string LeaveTypeName { get; set; } = string.Empty;
    public decimal MaxLeaveDaysPerYear { get; set; }
    public decimal MaxConsecutiveDaysPerRequest { get; set; }
    public int MinimumNoticeDays { get; set; }
    public bool CarryForwardAllowed { get; set; }
    public decimal CarryForwardCapDays { get; set; }
}

public class ValidateLeavePolicyRequest
{
    public int UserId { get; set; }
    public string LeaveType { get; set; } = string.Empty;
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
}

public class LeavePolicyValidationResult
{
    public bool IsValid { get; set; }
    public string Message { get; set; } = string.Empty;
    public decimal TotalWorkingDays { get; set; }
    public EffectiveLeavePolicyResponse? EffectivePolicy { get; set; }
}
