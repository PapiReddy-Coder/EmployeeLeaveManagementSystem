using System.ComponentModel.DataAnnotations;

namespace EmployeeLeaveManagementSystem.Models;

public class FeatureToggle
{
    public int FeatureToggleId { get; set; }
    [MaxLength(150)] public string FeatureKey { get; set; } = string.Empty;
    [MaxLength(200)] public string DisplayName { get; set; } = string.Empty;
    [MaxLength(500)] public string? Description { get; set; }
    public bool IsEnabled { get; set; }
    public bool IsCritical { get; set; }
    public bool IsActive { get; set; } = true;
    public int CreatedBy { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public int? UpdatedBy { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public int? DeletedBy { get; set; }
    public DateTime? DeletedDate { get; set; }
    [MaxLength(500)] public string? DeleteReason { get; set; }
    [Timestamp] public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
