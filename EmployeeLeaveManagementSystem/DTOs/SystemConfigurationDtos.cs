using System.ComponentModel.DataAnnotations;

namespace EmployeeLeaveManagementSystem.DTOs;

public sealed class CreateSystemConfigurationRequest
{
    [Required, RegularExpression("^[A-Za-z][A-Za-z0-9._-]{2,149}$")] public string Key { get; set; } = string.Empty;
    [Required, MaxLength(4000)] public string Value { get; set; } = string.Empty;
    [Required, RegularExpression("String|Integer|Decimal|Boolean|DateTime|Json|StringList")] public string DataType { get; set; } = "String";
    [Required, MaxLength(100)] public string Category { get; set; } = "General";
    [MaxLength(500)] public string? Description { get; set; }
    public bool IsSensitive { get; set; }
    [MaxLength(500)] public string? Reason { get; set; }
}

public sealed class UpdateSystemConfigurationRequest
{
    [Required, MaxLength(4000)] public string Value { get; set; } = string.Empty;
    [MaxLength(500)] public string? Description { get; set; }
    [MaxLength(500)] public string? Reason { get; set; }
    [Required] public string RowVersion { get; set; } = string.Empty;
}

public sealed class DeleteConfigurationRequest
{
    [MaxLength(500)] public string? Reason { get; set; }
    [Required] public string RowVersion { get; set; } = string.Empty;
}

public sealed class SystemConfigurationResponse
{
    public int Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string DataType { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsSensitive { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class CreateFeatureToggleRequest
{
    [Required, RegularExpression("^[A-Za-z][A-Za-z0-9._-]{2,149}$")] public string Key { get; set; } = string.Empty;
    [Required, MaxLength(200)] public string DisplayName { get; set; } = string.Empty;
    [MaxLength(500)] public string? Description { get; set; }
    public bool IsEnabled { get; set; }
    [MaxLength(500)] public string? Reason { get; set; }
}

public sealed class UpdateFeatureToggleRequest
{
    public bool IsEnabled { get; set; }
    [MaxLength(500)] public string? Description { get; set; }
    [MaxLength(500)] public string? Reason { get; set; }
    [Required] public string RowVersion { get; set; } = string.Empty;
}

public sealed class FeatureToggleResponse
{
    public int Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsEnabled { get; set; }
    public bool IsCritical { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class FeatureToggleStatusResponse
{
    public string Key { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
}

public sealed class ConfigurationHistoryResponse
{
    public long Id { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public string ChangeType { get; set; } = string.Empty;
    public string? PreviousValue { get; set; }
    public string? UpdatedValue { get; set; }
    public int ChangedBy { get; set; }
    public DateTime ChangedDate { get; set; }
    public string? Reason { get; set; }
}
