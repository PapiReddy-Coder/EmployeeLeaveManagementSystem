using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeLeaveManagementSystem.Models;

public class LeavePolicyConfiguration
{
    public int LeavePolicyConfigurationId { get; set; }

    [Required]
    [MaxLength(150)]
    public string PolicyName { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string ScopeType { get; set; } = "Organization"; // Organization / Department

    public int? DepartmentId { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedDate { get; set; }

    [ForeignKey(nameof(DepartmentId))]
    public Department? Department { get; set; }

    public ICollection<LeavePolicyRule> Rules { get; set; } = new List<LeavePolicyRule>();
}
