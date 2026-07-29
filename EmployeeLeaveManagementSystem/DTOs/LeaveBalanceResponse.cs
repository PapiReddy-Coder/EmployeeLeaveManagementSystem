namespace EmployeeLeaveManagementSystem.DTOs;

public class LeaveBalanceResponse
{
    public int UserId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string LeaveType { get; set; } = string.Empty;
    public string LeaveTypeName { get; set; } = string.Empty;
    public decimal TotalCredited { get; set; }
    public decimal Used { get; set; }
    public decimal AvailableBalance { get; set; }
    public string? UpdatedDate { get; set; }
}
