using System.ComponentModel.DataAnnotations;

namespace EmployeeLeaveManagementSystem.DTOs;

public class AssignManagerRequest
{
    [Required]
    public int ManagerId { get; set; }
}
