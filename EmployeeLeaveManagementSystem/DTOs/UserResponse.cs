namespace EmployeeLeaveManagementSystem.DTOs;

public class UserResponse
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int? ManagerId { get; set; }
    public string? ManagerName { get; set; }
    public string CreatedDate { get; set; } = string.Empty;
    public string? UpdatedDate { get; set; }
}
