namespace EmployeeLeaveManagementSystem.DTOs;

public class NotificationResponse
{
    public int NotificationId { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public string CreatedDate { get; set; } = string.Empty;
    public string? ReadDate { get; set; }
}
