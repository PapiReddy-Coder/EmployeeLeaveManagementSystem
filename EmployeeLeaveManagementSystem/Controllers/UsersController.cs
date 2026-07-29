using Asp.Versioning;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Helpers;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EmployeeLeaveManagementSystem.Controllers;

[ApiController]
[ApiVersion("1.0")]
[ApiVersion("2.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserManagementService _userManagementService;
    private readonly ILogger<UsersController> _logger;

    public UsersController(IUserManagementService userManagementService, ILogger<UsersController> logger)
    {
        _userManagementService = userManagementService;
        _logger = logger;
    }

    /// <summary>
    /// Admin-only user registration. No self-registration is allowed.
    /// </summary>
    [HttpPost("register")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RegisterUser([FromBody] RegisterUserRequest request)
    {
        var result = await _userManagementService.RegisterUserAsync(request);
        _logger.LogInformation("User registered by Admin. UserId: {UserId}, Email: {Email}", result.UserId, result.Email);
        return Ok(ApiResponse<UserResponse>.Ok(result, "User registered successfully."));
    }

    /// <summary>
    /// Updates the logged-in user's own profile.
    /// </summary>
    [HttpPut("profile")]
    [Authorize(Roles = "Admin,Manager,Employee")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var userId = GetCurrentUserId();
        var result = await _userManagementService.UpdateOwnProfileAsync(userId, request);
        _logger.LogInformation("User profile updated. UserId: {UserId}", userId);
        return Ok(ApiResponse<UserResponse>.Ok(result, "Profile updated successfully."));
    }

    /// <summary>
    /// Admin-only role assignment.
    /// </summary>
    [HttpPut("assign-role/{userId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AssignRole(int userId, [FromBody] AssignRoleRequest request)
    {
        var result = await _userManagementService.AssignRoleAsync(userId, request);
        _logger.LogInformation("User role updated. UserId: {UserId}, Role: {Role}", userId, result.Role);
        return Ok(ApiResponse<UserResponse>.Ok(result, "User role updated successfully."));
    }

    /// <summary>
    /// Admin-only manager assignment. ManagerId must reference an active Manager user.
    /// </summary>
    [HttpPut("assign-manager/{userId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AssignManager(int userId, [FromBody] AssignManagerRequest request)
    {
        var result = await _userManagementService.AssignManagerAsync(userId, request);
        _logger.LogInformation("Manager assigned. UserId: {UserId}, ManagerId: {ManagerId}", userId, result.ManagerId);
        return Ok(ApiResponse<UserResponse>.Ok(result, "Manager assigned successfully."));
    }

    /// <summary>
    /// Admin-only user status management. Inactive users cannot login.
    /// </summary>
    [HttpPut("status/{userId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateStatus(int userId, [FromBody] UpdateUserStatusRequest request)
    {
        var result = await _userManagementService.UpdateStatusAsync(userId, request);
        _logger.LogInformation("User status updated. UserId: {UserId}, IsActive: {IsActive}", userId, result.IsActive);
        return Ok(ApiResponse<UserResponse>.Ok(result, "User status updated successfully."));
    }

    private int GetCurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new UnauthorizedAccessException("Invalid token.");
        }

        return Convert.ToInt32(value);
    }
}
