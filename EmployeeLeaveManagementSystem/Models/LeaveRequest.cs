using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeLeaveManagementSystem.Models;

public class LeaveRequest
{
    public int LeaveId { get; set; }

    [Required]
    public int UserId { get; set; }

    [Required]
    [MaxLength(20)]
    public string LeaveType { get; set; } = string.Empty; // CL, SL, EL

    [Column(TypeName = "date")]
    public DateTime FromDate { get; set; }

    [Column(TypeName = "date")]
    public DateTime ToDate { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal TotalDays { get; set; }

    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected, Cancelled

    public int? ManagerId { get; set; }

    public int? ApprovedBy { get; set; }

    public DateTime? ApprovedDate { get; set; }

    [MaxLength(500)]
    public string? ManagerRemarks { get; set; }

    public int? CancelledBy { get; set; }

    public DateTime? CancelledDate { get; set; }

    [MaxLength(500)]
    public string? CancelRemarks { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;

    public User? Manager { get; set; }
}
