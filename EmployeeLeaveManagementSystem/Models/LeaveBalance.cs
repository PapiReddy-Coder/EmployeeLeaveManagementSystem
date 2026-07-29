using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeLeaveManagementSystem.Models;

public class LeaveBalance
{
    public int LeaveBalanceId { get; set; }

    [Required]
    public int UserId { get; set; }

    [Required]
    [MaxLength(20)]
    public string LeaveType { get; set; } = string.Empty; // CL, SL, EL

    [Column(TypeName = "decimal(6,2)")]
    public decimal TotalCredited { get; set; }

    [Column(TypeName = "decimal(6,2)")]
    public decimal Used { get; set; }

    [Column(TypeName = "decimal(6,2)")]
    public decimal AvailableBalance { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedDate { get; set; }

    public User User { get; set; } = null!;
}
