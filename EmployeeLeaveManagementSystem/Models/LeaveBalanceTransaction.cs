using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeLeaveManagementSystem.Models;

public class LeaveBalanceTransaction
{
    public int TransactionId { get; set; }

    public int UserId { get; set; }

    [Required]
    [MaxLength(20)]
    public string LeaveType { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string TransactionType { get; set; } = string.Empty; // Initial, Accrual, Debit, Reversal

    [Column(TypeName = "decimal(6,2)")]
    public decimal Days { get; set; }

    public int? LeaveId { get; set; }

    public int? AccrualYear { get; set; }

    public int? AccrualMonth { get; set; }

    [MaxLength(500)]
    public string? Remarks { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
