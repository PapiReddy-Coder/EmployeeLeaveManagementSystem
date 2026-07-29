using System.ComponentModel.DataAnnotations;

namespace EmployeeLeaveManagementSystem.Models;

public class EmployeeProfileSetting
{
    public int EmployeeProfileSettingId { get; set; }
    public int UserId { get; set; }
    [MaxLength(20)] public string Language { get; set; } = "en";
    [MaxLength(100)] public string TimeZone { get; set; } = "UTC";
    [MaxLength(30)] public string DateFormat { get; set; } = "dd-MM-yyyy";
    [MaxLength(10)] public string Theme { get; set; } = "System";
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedDate { get; set; }
    public User User { get; set; } = null!;
}
