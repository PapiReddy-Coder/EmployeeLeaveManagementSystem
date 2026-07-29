namespace EmployeeLeaveManagementSystem.DTOs;

public class WorkflowStepRequest
{
    public int LevelNumber { get; set; }
    public string ApproverType { get; set; } = "Manager";
    public string? ApproverRole { get; set; }
    public int? ApproverUserId { get; set; }
}

public class CreateWorkflowConfigurationRequest
{
    public string WorkflowName { get; set; } = string.Empty;
    public string ScopeType { get; set; } = "Organization";
    public int? DepartmentId { get; set; }
    public string? LeaveType { get; set; }
    public List<WorkflowStepRequest> Steps { get; set; } = new();
}

public class WorkflowConfigurationResponse
{
    public int WorkflowConfigurationId { get; set; }
    public string WorkflowName { get; set; } = string.Empty;
    public string ScopeType { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public string? LeaveType { get; set; }
    public bool IsActive { get; set; }
    public List<WorkflowStepResponse> Steps { get; set; } = new();
}

public class WorkflowStepResponse
{
    public int WorkflowStepId { get; set; }
    public int LevelNumber { get; set; }
    public string ApproverType { get; set; } = string.Empty;
    public string? ApproverRole { get; set; }
    public int? ApproverUserId { get; set; }
    public string? ApproverName { get; set; }
}

public class WorkflowProgressResponse
{
    public int LeaveId { get; set; }
    public string CurrentApprovalStage { get; set; } = string.Empty;
    public List<ApprovalProgressStepResponse> CompletedApprovers { get; set; } = new();
    public List<ApprovalProgressStepResponse> PendingApprovers { get; set; } = new();
    public string FinalStatus { get; set; } = string.Empty;
}

public class ApprovalProgressStepResponse
{
    public int LevelNumber { get; set; }
    public int ApproverUserId { get; set; }
    public string ApproverName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Remarks { get; set; }
    public string? ActionDate { get; set; }
}
