using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeLeaveManagementSystem.Models;

public class LeavePolicy
{
    public int LeavePolicyId { get; set; }

    [Required]
    [MaxLength(20)]
    public string LeaveType { get; set; } = string.Empty; // CL, SL, EL

    [Required]
    [MaxLength(100)]
    public string LeaveTypeName { get; set; } = string.Empty;

    [Column(TypeName = "decimal(6,2)")]
    public decimal InitialBalance { get; set; }

    [Column(TypeName = "decimal(6,2)")]
    public decimal MonthlyAccrual { get; set; }

    public int MinimumNoticeDays { get; set; }

    public bool IsActive { get; set; } = true;
}
