using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeLeaveManagementSystem.Models;

public class WorkflowConfiguration
{
    public int WorkflowConfigurationId { get; set; }

    [Required]
    [MaxLength(150)]
    public string WorkflowName { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string ScopeType { get; set; } = "Organization"; // Organization / Department

    public int? DepartmentId { get; set; }

    [MaxLength(20)]
    public string? LeaveType { get; set; } // null means all leave types

    public bool IsActive { get; set; } = true;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedDate { get; set; }

    [ForeignKey(nameof(DepartmentId))]
    public Department? Department { get; set; }

    public ICollection<WorkflowStep> Steps { get; set; } = new List<WorkflowStep>();
}
