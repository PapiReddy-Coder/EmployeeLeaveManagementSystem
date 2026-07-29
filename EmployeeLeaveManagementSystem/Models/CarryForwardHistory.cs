using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeLeaveManagementSystem.Models;

public class CarryForwardHistory
{
    public int CarryForwardHistoryId { get; set; }

    public int UserId { get; set; }

    [Required]
    [MaxLength(20)]
    public string LeaveType { get; set; } = string.Empty;

    public int FromYear { get; set; }

    public int ToYear { get; set; }

    public decimal UnusedDays { get; set; }

    public decimal CarriedForwardDays { get; set; }

    public DateTime ProcessedDate { get; set; } = DateTime.UtcNow;

    [MaxLength(500)]
    public string? Remarks { get; set; }

    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = null!;
}
