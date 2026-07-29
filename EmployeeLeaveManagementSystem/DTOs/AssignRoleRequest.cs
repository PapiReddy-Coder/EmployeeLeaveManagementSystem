using System.ComponentModel.DataAnnotations;

namespace EmployeeLeaveManagementSystem.DTOs;

public class AssignRoleRequest
{
    [Required]
    [RegularExpression("Admin|Manager|Employee", ErrorMessage = "Role must be Admin, Manager, or Employee.")]
    public string Role { get; set; } = string.Empty;
}
