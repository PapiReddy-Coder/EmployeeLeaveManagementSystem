using System.ComponentModel.DataAnnotations;

namespace EmployeeLeaveManagementSystem.Models;

public class ConfigurationHistory
{
    public long ConfigurationHistoryId { get; set; }
    [MaxLength(30)] public string EntityType { get; set; } = string.Empty;
    public int EntityId { get; set; }
    [MaxLength(150)] public string ConfigurationKey { get; set; } = string.Empty;
    [MaxLength(30)] public string ChangeType { get; set; } = string.Empty;
    [MaxLength(4000)] public string? PreviousValue { get; set; }
    [MaxLength(4000)] public string? UpdatedValue { get; set; }
    public int ChangedBy { get; set; }
    public DateTime ChangedDate { get; set; } = DateTime.UtcNow;
    [MaxLength(500)] public string? Reason { get; set; }
}
