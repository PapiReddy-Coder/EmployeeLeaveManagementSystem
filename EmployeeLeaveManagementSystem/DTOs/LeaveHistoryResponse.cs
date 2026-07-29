namespace EmployeeLeaveManagementSystem.DTOs;

public class LeaveHistoryResponse
{
    public int LeaveId { get; set; }
    public int UserId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public int? ManagerId { get; set; }
    public string? ManagerName { get; set; }
    public string LeaveType { get; set; } = string.Empty;
    public string LeaveTypeName { get; set; } = string.Empty;
    public string FromDate { get; set; } = string.Empty;
    public string ToDate { get; set; } = string.Empty;
    public decimal TotalDays { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? ManagerRemarks { get; set; }
    public string CreatedDate { get; set; } = string.Empty;
    public string? ApprovedDate { get; set; }
    public string? CancelledDate { get; set; }
}
