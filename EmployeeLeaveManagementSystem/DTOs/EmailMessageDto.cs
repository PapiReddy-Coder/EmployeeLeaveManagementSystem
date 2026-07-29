namespace EmployeeLeaveManagementSystem.DTOs;

public class EmailMessageDto
{
    public int UserId { get; set; }

    public string ToEmail { get; set; } = string.Empty;

    public string ToName { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string HtmlBody { get; set; } = string.Empty;
}
