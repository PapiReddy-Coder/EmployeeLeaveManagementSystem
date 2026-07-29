namespace EmployeeLeaveManagementSystem.DTOs;

public class NotificationDispatchMessage
{
    public int UserId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public string? EmailSubject { get; set; }

    public string? EmailHtmlBody { get; set; }

    public int Attempt { get; set; } = 1;

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
