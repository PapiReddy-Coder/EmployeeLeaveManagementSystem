
using EmployeeLeaveManagementSystem.DTOs;
namespace EmployeeLeaveManagementSystem.Services.Interfaces;
public interface IAuthService { Task<LoginResponse> LoginAsync(LoginRequest request); }
