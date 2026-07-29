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
[Authorize(Roles = "Admin,Manager")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(IDashboardService dashboardService, ILogger<DashboardController> logger)
    {
        _dashboardService = dashboardService;
        _logger = logger;
    }

    /// <summary>
    /// Returns Admin/Manager dashboard summary. Admin receives organization-wide data; Manager receives assigned team scoped data.
    /// </summary>
    [HttpGet("summary")]
    public async Task<IActionResult> GetDashboardSummary()
    {
        var userId = GetCurrentUserId();
        var role = GetCurrentUserRole();

        var result = await _dashboardService.GetDashboardSummaryAsync(userId, role);

        _logger.LogInformation("Dashboard summary requested. UserId: {UserId}, Role: {Role}", userId, role);

        return Ok(ApiResponse<DashboardSummaryResponse>.Ok(result, "Dashboard summary retrieved successfully."));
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

    private string GetCurrentUserRole()
    {
        var value = User.FindFirstValue(ClaimTypes.Role);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new UnauthorizedAccessException("Invalid token role.");
        }

        return value;
    }
}
