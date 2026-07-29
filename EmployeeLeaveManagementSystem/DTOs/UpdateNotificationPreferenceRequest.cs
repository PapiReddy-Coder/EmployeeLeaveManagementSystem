namespace EmployeeLeaveManagementSystem.DTOs;

public class UpdateNotificationPreferenceRequest
{
    public bool EmailNotificationsEnabled { get; set; }

    public bool RealTimeNotificationsEnabled { get; set; }
}
