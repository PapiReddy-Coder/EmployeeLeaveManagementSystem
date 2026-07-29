using System.ComponentModel.DataAnnotations;

namespace EmployeeLeaveManagementSystem.Models;

public class SystemConfiguration
{
    public int SystemConfigurationId { get; set; }
    [MaxLength(150)] public string ConfigurationKey { get; set; } = string.Empty;
    [MaxLength(4000)] public string ConfigurationValue { get; set; } = string.Empty;
    [MaxLength(30)] public string DataType { get; set; } = "String";
    [MaxLength(100)] public string Category { get; set; } = "General";
    [MaxLength(500)] public string? Description { get; set; }
    public bool IsSensitive { get; set; }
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
