using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeLeaveManagementSystem.Models;

public class LeaveApprovalStep
{
    public int LeaveApprovalStepId { get; set; }

    public int LeaveId { get; set; }

    public int LevelNumber { get; set; }

    public int ApproverUserId { get; set; }

    public int? OriginalApproverUserId { get; set; }

    public int? DelegationId { get; set; }

    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = "Pending"; // Pending / Approved / Rejected / Skipped

    public DateTime? ActionDate { get; set; }

    [MaxLength(500)]
    public string? Remarks { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(LeaveId))]
    public LeaveRequest LeaveRequest { get; set; } = null!;

    [ForeignKey(nameof(ApproverUserId))]
    public User ApproverUser { get; set; } = null!;

    [ForeignKey(nameof(OriginalApproverUserId))]
    public User? OriginalApproverUser { get; set; }
}
