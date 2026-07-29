using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeLeaveManagementSystem.Models;

public class LeavePolicyRule
{
    public int LeavePolicyRuleId { get; set; }

    public int LeavePolicyConfigurationId { get; set; }

    [Required]
    [MaxLength(20)]
    public string LeaveType { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LeaveTypeName { get; set; } = string.Empty;

    public decimal? MaxLeaveDaysPerYear { get; set; }

    public decimal? MaxConsecutiveDaysPerRequest { get; set; }

    public int? MinimumNoticeDays { get; set; }

    public bool? CarryForwardAllowed { get; set; }

    public decimal? CarryForwardCapDays { get; set; }

    public bool IsActive { get; set; } = true;

    [ForeignKey(nameof(LeavePolicyConfigurationId))]
    public LeavePolicyConfiguration PolicyConfiguration { get; set; } = null!;
}
