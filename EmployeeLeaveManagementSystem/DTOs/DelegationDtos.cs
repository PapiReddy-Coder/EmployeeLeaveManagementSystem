namespace EmployeeLeaveManagementSystem.DTOs;

public class CreateDelegationRequest
{
    public int? FromManagerId { get; set; }
    public int ToManagerId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string? Reason { get; set; }
}

public class DelegationResponse
{
    public int ApprovalDelegationId { get; set; }
    public int FromManagerId { get; set; }
    public string FromManagerName { get; set; } = string.Empty;
    public int ToManagerId { get; set; }
    public string ToManagerName { get; set; } = string.Empty;
    public string StartDate { get; set; } = string.Empty;
    public string EndDate { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Reason { get; set; }
}
