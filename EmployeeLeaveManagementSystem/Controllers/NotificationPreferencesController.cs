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
[Route("api/v{version:apiVersion}/notification-preferences")]
[Authorize(Roles = "Admin,Manager,Employee")]
public class NotificationPreferencesController : ControllerBase
{
    private readonly INotificationPreferenceService _preferenceService;

    public NotificationPreferencesController(INotificationPreferenceService preferenceService)
    {
        _preferenceService = preferenceService;
    }

    /// <summary>
    /// Retrieves notification preferences for the logged-in user.
    /// </summary>
    [HttpGet("my")]
    public async Task<IActionResult> GetMyPreferences()
    {
        var userId = GetCurrentUserId();
        var result = await _preferenceService.GetMyPreferencesAsync(userId);
        return Ok(ApiResponse<NotificationPreferenceResponse>.Ok(result, "Notification preferences retrieved successfully."));
    }

    /// <summary>
    /// Updates email and real-time notification preferences for the logged-in user.
    /// </summary>
    [HttpPut("my")]
    public async Task<IActionResult> UpdateMyPreferences([FromBody] UpdateNotificationPreferenceRequest request)
    {
        var userId = GetCurrentUserId();
        var result = await _preferenceService.UpdateMyPreferencesAsync(userId, request);
        return Ok(ApiResponse<NotificationPreferenceResponse>.Ok(result, "Notification preferences updated successfully."));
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
