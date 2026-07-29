namespace EmployeeLeaveManagementSystem.DTOs;

public class DashboardSummaryResponse
{
    public string Scope { get; set; } = string.Empty;
    public int TotalActiveEmployees { get; set; }
    public int PendingLeaveRequestsCount { get; set; }
    public int ApprovedRequestsCurrentMonth { get; set; }
    public int RejectedRequestsCurrentMonth { get; set; }
    public int TotalNotificationsCount { get; set; }
    public int UnreadNotificationsCount { get; set; }
    public string CurrentMonth { get; set; } = string.Empty;
    public string GeneratedAt { get; set; } = string.Empty;
}
