using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeLeaveManagementSystem.Models;

public class WorkflowStep
{
    public int WorkflowStepId { get; set; }

    public int WorkflowConfigurationId { get; set; }

    public int LevelNumber { get; set; }

    [Required]
    [MaxLength(50)]
    public string ApproverType { get; set; } = "Manager"; // Manager / Role / User

    [MaxLength(50)]
    public string? ApproverRole { get; set; }

    public int? ApproverUserId { get; set; }

    public bool IsActive { get; set; } = true;

    [ForeignKey(nameof(WorkflowConfigurationId))]
    public WorkflowConfiguration WorkflowConfiguration { get; set; } = null!;

    [ForeignKey(nameof(ApproverUserId))]
    public User? ApproverUser { get; set; }
}
