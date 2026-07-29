using System.ComponentModel.DataAnnotations;

namespace EmployeeLeaveManagementSystem.Models;

public class LoginHistory
{
    public long LoginHistoryId { get; set; }
    public int? UserId { get; set; }
    [MaxLength(150)] public string AttemptedEmail { get; set; } = string.Empty;
    public bool IsSuccessful { get; set; }
    public DateTime LoginDate { get; set; } = DateTime.UtcNow;
    [MaxLength(64)] public string? IpAddress { get; set; }
    [MaxLength(500)] public string? UserAgent { get; set; }
    [MaxLength(250)] public string? FailureReason { get; set; }
    public User? User { get; set; }
}
