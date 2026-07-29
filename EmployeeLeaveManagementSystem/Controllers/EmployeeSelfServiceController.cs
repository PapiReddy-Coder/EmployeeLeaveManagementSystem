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
[Route("api/v{version:apiVersion}/employee-self-service")]
[Authorize(Roles = "Admin,Manager,Employee")]
public class EmployeeSelfServiceController : ControllerBase
{
    private readonly IEmployeeSelfServiceService _service;
    private readonly INotificationPreferenceService _notificationPreferences;

    public EmployeeSelfServiceController(
        IEmployeeSelfServiceService service,
        INotificationPreferenceService notificationPreferences)
    {
        _service = service;
        _notificationPreferences = notificationPreferences;
    }

    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile()
    {
        var result = await _service.GetProfileAsync(UserId());

        return Ok(ApiResponse<EmployeeProfileResponse>.Ok(
            result,
            "Profile retrieved successfully."));
    }

    [HttpPut("profile/personal")]
    public async Task<IActionResult> UpdatePersonal(
        [FromBody] UpdatePersonalInformationRequest request)
    {
        var result = await _service.UpdatePersonalInformationAsync(
            UserId(),
            request,
            Ip());

        return Ok(ApiResponse<EmployeeProfileResponse>.Ok(
            result,
            "Personal information updated successfully."));
    }

    [HttpPut("profile/contact")]
    public async Task<IActionResult> UpdateContact(
        [FromBody] UpdateContactInformationRequest request)
    {
        var result = await _service.UpdateContactInformationAsync(
            UserId(),
            request,
            Ip());

        return Ok(ApiResponse<EmployeeProfileResponse>.Ok(
            result,
            "Contact information updated successfully."));
    }

    [HttpPost("profile-picture")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(
        typeof(ApiResponse<ProfilePictureResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UploadProfilePicture(
        [FromForm] ProfilePictureUploadRequest request)
    {
        if (request.File == null || request.File.Length == 0)
        {
            return BadRequest(ApiResponse<object>.Fail(
                "Please select a profile picture."));
        }

        var result = await _service.UploadProfilePictureAsync(
            UserId(),
            request.File);

        return Ok(ApiResponse<ProfilePictureResponse>.Ok(
            result,
            "Profile picture uploaded successfully."));
    }

    [HttpGet("profile-picture")]
    public async Task<IActionResult> GetProfilePicture(
        CancellationToken cancellationToken)
    {
        var result = await _service.GetProfilePictureAsync(
            UserId(),
            cancellationToken);

        return File(
            result.Stream,
            result.ContentType,
            result.FileName);
    }

    [HttpGet("employment-details")]
    public async Task<IActionResult> GetEmploymentDetails()
    {
        var result = await _service.GetEmploymentDetailsAsync(UserId());

        return Ok(ApiResponse<EmploymentDetailsResponse>.Ok(
            result,
            "Employment details retrieved successfully."));
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard()
    {
        var role = User.FindFirstValue(ClaimTypes.Role) ?? "Employee";

        var result = await _service.GetDashboardAsync(
            UserId(),
            role);

        return Ok(ApiResponse<SelfServiceDashboardResponse>.Ok(
            result,
            "Dashboard retrieved successfully."));
    }

    [HttpPut("change-password")]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request)
    {
        await _service.ChangePasswordAsync(
            UserId(),
            request,
            Ip());

        return Ok(ApiResponse<object>.Ok(
            new { },
            "Password changed successfully. Use the new password for future logins."));
    }

    [HttpGet("notification-preferences")]
    public async Task<IActionResult> GetNotificationPreferences()
    {
        var result =
            await _notificationPreferences.GetMyPreferencesAsync(UserId());

        return Ok(ApiResponse<NotificationPreferenceResponse>.Ok(
            result,
            "Notification preferences retrieved successfully."));
    }

    [HttpPut("notification-preferences")]
    public async Task<IActionResult> UpdateNotificationPreferences(
        [FromBody] UpdateNotificationPreferenceRequest request)
    {
        var result =
            await _notificationPreferences.UpdateMyPreferencesAsync(
                UserId(),
                request);

        return Ok(ApiResponse<NotificationPreferenceResponse>.Ok(
            result,
            "Notification preferences updated successfully."));
    }

    [HttpGet("profile-settings")]
    public async Task<IActionResult> GetProfileSettings()
    {
        var result = await _service.GetProfileSettingsAsync(UserId());

        return Ok(ApiResponse<EmployeeProfileSettingsResponse>.Ok(
            result,
            "Profile settings retrieved successfully."));
    }

    [HttpPut("profile-settings")]
    public async Task<IActionResult> UpdateProfileSettings(
        [FromBody] UpdateEmployeeProfileSettingsRequest request)
    {
        var result = await _service.UpdateProfileSettingsAsync(
            UserId(),
            request,
            Ip());

        return Ok(ApiResponse<EmployeeProfileSettingsResponse>.Ok(
            result,
            "Profile settings updated successfully."));
    }

    [HttpGet("login-history")]
    public async Task<IActionResult> GetLoginHistory(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        if (pageNumber < 1)
        {
            return BadRequest(ApiResponse<object>.Fail(
                "Page number must be greater than zero."));
        }

        if (pageSize < 1 || pageSize > 100)
        {
            return BadRequest(ApiResponse<object>.Fail(
                "Page size must be between 1 and 100."));
        }

        var result = await _service.GetLoginHistoryAsync(
            UserId(),
            pageNumber,
            pageSize);

        return Ok(ApiResponse<List<LoginHistoryResponse>>.Ok(
            result,
            "Login history retrieved successfully."));
    }

    [HttpGet("leave-history")]
    public async Task<IActionResult> SearchLeaveHistory(
        [FromQuery] LeaveHistorySearchRequest request)
    {
        var result = await _service.SearchLeaveHistoryAsync(
            UserId(),
            request);

        return Ok(ApiResponse<SelfServiceLeaveHistoryResponse>.Ok(
            result,
            "Leave history retrieved successfully."));
    }

    [HttpGet("leave-history/export/csv")]
    public async Task<IActionResult> ExportCsv(
        [FromQuery] LeaveHistorySearchRequest request)
    {
        var content = await _service.ExportLeaveHistoryCsvAsync(
            UserId(),
            request,
            Ip());

        return File(
            content,
            "text/csv",
            $"leave-history-{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }

    [HttpGet("leave-history/export/excel")]
    public async Task<IActionResult> ExportExcel(
        [FromQuery] LeaveHistorySearchRequest request)
    {
        var content = await _service.ExportLeaveHistoryExcelAsync(
            UserId(),
            request,
            Ip());

        return File(
            content,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"leave-history-{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx");
    }

    private int UserId()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var userId))
        {
            throw new UnauthorizedAccessException(
                "The authenticated user ID is invalid.");
        }

        return userId;
    }

    private string? Ip()
    {
        return HttpContext.Connection.RemoteIpAddress?.ToString();
    }
}