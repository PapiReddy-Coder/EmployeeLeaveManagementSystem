namespace EmployeeLeaveManagementSystem.DTOs;

public class AuditLogResponse
{
    public long AuditLogId { get; set; }
    public int? UserId { get; set; }
    public string? UserName { get; set; }
    public string ModuleName { get; set; } = string.Empty;
    public string ActionName { get; set; } = string.Empty;
    public string? EntityName { get; set; }
    public string? EntityId { get; set; }
    public string? PreviousValues { get; set; }
    public string? UpdatedValues { get; set; }
    public string? RequestIdentifier { get; set; }
    public string? IpAddress { get; set; }
    public string CreatedDate { get; set; } = string.Empty;
}

public class AuditLogFilterRequest
{
    public int? UserId { get; set; }
    public string? ModuleName { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

public class AuditCreateRequest
{
    public int? UserId { get; set; }
    public string? UserName { get; set; }
    public string ModuleName { get; set; } = string.Empty;
    public string ActionName { get; set; } = string.Empty;
    public string? EntityName { get; set; }
    public string? EntityId { get; set; }
    public object? PreviousValues { get; set; }
    public object? UpdatedValues { get; set; }
    public string? RequestIdentifier { get; set; }
    public string? IpAddress { get; set; }
}
