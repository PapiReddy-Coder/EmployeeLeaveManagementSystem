using EmployeeLeaveManagementSystem.Models;
namespace EmployeeLeaveManagementSystem.Services.Interfaces;
public interface IJwtService
{
    Task<(string Token, DateTime ExpiresAt)> GenerateTokenAsync(User user, CancellationToken ct = default);
}
