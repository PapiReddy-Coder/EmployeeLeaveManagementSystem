namespace EmployeeLeaveManagementSystem.DTOs;

public class NotificationPreferenceResponse
{
    public int UserId { get; set; }

    public string UserName { get; set; } = string.Empty;

    public bool EmailNotificationsEnabled { get; set; }

    public bool RealTimeNotificationsEnabled { get; set; }

    public string? UpdatedDate { get; set; }
}
