using EmployeeLeaveManagementSystem.DTOs;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface IUserManagementService
{
    Task<UserResponse> RegisterUserAsync(RegisterUserRequest request);
    Task<UserResponse> UpdateOwnProfileAsync(int userId, UpdateProfileRequest request);
    Task<UserResponse> AssignRoleAsync(int userId, AssignRoleRequest request);
    Task<UserResponse> UpdateStatusAsync(int userId, UpdateUserStatusRequest request);
    Task<UserResponse> AssignManagerAsync(int userId, AssignManagerRequest request);
}
