using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeLeaveManagementSystem.Models;

public class ApprovalDelegation
{
    public int ApprovalDelegationId { get; set; }

    public int FromManagerId { get; set; }

    public int ToManagerId { get; set; }

    [Column(TypeName = "date")]
    public DateTime StartDate { get; set; }

    [Column(TypeName = "date")]
    public DateTime EndDate { get; set; }

    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = "Scheduled"; // Scheduled / Active / Expired / Revoked

    [MaxLength(500)]
    public string? Reason { get; set; }

    public int CreatedBy { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedDate { get; set; }

    [ForeignKey(nameof(FromManagerId))]
    public User FromManager { get; set; } = null!;

    [ForeignKey(nameof(ToManagerId))]
    public User ToManager { get; set; } = null!;
}
