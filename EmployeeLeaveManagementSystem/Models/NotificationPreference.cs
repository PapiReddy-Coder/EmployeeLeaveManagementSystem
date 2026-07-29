using System.ComponentModel.DataAnnotations;

namespace EmployeeLeaveManagementSystem.Models;

public class NotificationPreference
{
    public int NotificationPreferenceId { get; set; }

    [Required]
    public int UserId { get; set; }

    public bool EmailNotificationsEnabled { get; set; } = true;

    public bool RealTimeNotificationsEnabled { get; set; } = true;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedDate { get; set; }

    public User User { get; set; } = null!;
}
