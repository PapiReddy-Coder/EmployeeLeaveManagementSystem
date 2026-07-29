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
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly ILogger<NotificationsController> _logger;

    public NotificationsController(INotificationService notificationService, ILogger<NotificationsController> logger)
    {
        _notificationService = notificationService;
        _logger = logger;
    }

    /// <summary>
    /// Admin-only API to send/store a notification in the database.
    /// </summary>
    [HttpPost("send")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SendNotification([FromBody] SendNotificationRequest request)
    {
        var adminUserId = GetCurrentUserId();
        var result = await _notificationService.SendNotificationAsync(adminUserId, request);
        _logger.LogInformation("Notification sent by Admin. NotificationId: {NotificationId}, UserId: {UserId}", result.NotificationId, result.UserId);
        return Ok(ApiResponse<NotificationResponse>.Ok(result, "Notification sent successfully."));
    }

    /// <summary>
    /// Retrieves notifications assigned to the logged-in user.
    /// </summary>
    [HttpGet("my")]
    [Authorize(Roles = "Admin,Manager,Employee")]
    public async Task<IActionResult> GetMyNotifications()
    {
        var userId = GetCurrentUserId();
        var result = await _notificationService.GetMyNotificationsAsync(userId);
        return Ok(ApiResponse<List<NotificationResponse>>.Ok(result, "Notifications retrieved successfully."));
    }

    /// <summary>
    /// Marks a notification assigned to the logged-in user as read.
    /// </summary>
    [HttpPut("read/{notificationId:int}")]
    [Authorize(Roles = "Admin,Manager,Employee")]
    public async Task<IActionResult> MarkAsRead(int notificationId)
    {
        var userId = GetCurrentUserId();
        var result = await _notificationService.MarkAsReadAsync(userId, notificationId);
        _logger.LogInformation("Notification marked as read. NotificationId: {NotificationId}, UserId: {UserId}", notificationId, userId);
        return Ok(ApiResponse<NotificationResponse>.Ok(result, "Notification marked as read."));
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
