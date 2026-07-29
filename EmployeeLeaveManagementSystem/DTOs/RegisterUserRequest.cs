using System.ComponentModel.DataAnnotations;

namespace EmployeeLeaveManagementSystem.DTOs;

public class RegisterUserRequest
{
    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(6)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [RegularExpression("Admin|Manager|Employee", ErrorMessage = "Role must be Admin, Manager, or Employee.")]
    public string Role { get; set; } = string.Empty;

    public int? ManagerId { get; set; }
}
