namespace EmployeeLeaveManagementSystem.DTOs;

public class ApplyLeaveResponse
{
    public int LeaveId { get; set; }
    public string LeaveType { get; set; } = string.Empty;
    public string LeaveTypeName { get; set; } = string.Empty;
    public string FromDate { get; set; } = string.Empty;
    public string ToDate { get; set; } = string.Empty;
    public decimal TotalDays { get; set; }
    public string Status { get; set; } = string.Empty;
    public string CreatedDate { get; set; } = string.Empty;
}
