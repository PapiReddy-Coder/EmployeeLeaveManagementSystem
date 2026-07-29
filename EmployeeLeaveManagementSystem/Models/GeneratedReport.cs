using System.ComponentModel.DataAnnotations;

namespace EmployeeLeaveManagementSystem.Models;

public class GeneratedReport
{
    public long GeneratedReportId { get; set; }

    [Required, MaxLength(200)]
    public string ReportName { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string ReportType { get; set; } = string.Empty;

    public int? GeneratedBy { get; set; }

    [MaxLength(150)]
    public string? GeneratedByName { get; set; }

    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public DateTime PeriodFrom { get; set; }
    public DateTime PeriodTo { get; set; }

    [Required, MaxLength(20)]
    public string FileFormat { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? FilePath { get; set; }

    [Required, MaxLength(30)]
    public string Status { get; set; } = "Pending";

    [MaxLength(30)]
    public string GenerationMode { get; set; } = "Manual";

    [MaxLength(2000)]
    public string? FilterJson { get; set; }

    [MaxLength(2000)]
    public string? FailureReason { get; set; }

    public long? FileSizeBytes { get; set; }
    public bool IsDeleted { get; set; }
    public int? DeletedBy { get; set; }
    public DateTime? DeletedAt { get; set; }
}
