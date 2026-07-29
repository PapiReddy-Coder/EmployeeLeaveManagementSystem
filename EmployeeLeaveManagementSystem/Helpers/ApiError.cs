namespace EmployeeLeaveManagementSystem.Helpers;

public sealed class ApiError
{
    public string Field { get; set; } = string.Empty;
    public List<string> Messages { get; set; } = new();
}
