using System.ComponentModel.DataAnnotations;

namespace EmployeeLeaveManagementSystem.Models;

public class AuditLog
{
    public long AuditLogId { get; set; }

    public int? UserId { get; set; }

    [MaxLength(150)]
    public string? UserName { get; set; }

    [Required]
    [MaxLength(100)]
    public string ModuleName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string ActionName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? EntityName { get; set; }

    [MaxLength(100)]
    public string? EntityId { get; set; }

    public string? PreviousValues { get; set; }

    public string? UpdatedValues { get; set; }

    [MaxLength(100)]
    public string? RequestIdentifier { get; set; }

    [MaxLength(60)]
    public string? IpAddress { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
