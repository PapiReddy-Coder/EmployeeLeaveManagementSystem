namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface IPasswordPolicyService
{
    Task ValidateAsync(string password, CancellationToken ct = default);
}
