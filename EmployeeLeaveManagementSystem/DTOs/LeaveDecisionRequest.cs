
using System.ComponentModel.DataAnnotations;
namespace EmployeeLeaveManagementSystem.DTOs;

public class LeaveDecisionRequest
{
    [MaxLength(500)]
    public string? ManagerRemarks { get; set; }
}
