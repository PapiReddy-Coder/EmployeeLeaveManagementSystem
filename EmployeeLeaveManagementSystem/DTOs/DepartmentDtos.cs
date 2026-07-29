namespace EmployeeLeaveManagementSystem.DTOs;

public class CreateDepartmentRequest
{
    public string DepartmentName { get; set; } = string.Empty;
}

public class DepartmentResponse
{
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
