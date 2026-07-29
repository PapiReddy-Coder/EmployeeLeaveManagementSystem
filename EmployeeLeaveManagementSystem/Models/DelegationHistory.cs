using System.ComponentModel.DataAnnotations;

namespace EmployeeLeaveManagementSystem.Models;

public class DelegationHistory
{
    public int DelegationHistoryId { get; set; }

    public int ApprovalDelegationId { get; set; }

    [Required]
    [MaxLength(50)]
    public string Action { get; set; } = string.Empty;

    public int PerformedBy { get; set; }

    public DateTime PerformedDate { get; set; } = DateTime.UtcNow;

    [MaxLength(1000)]
    public string? Remarks { get; set; }
}
