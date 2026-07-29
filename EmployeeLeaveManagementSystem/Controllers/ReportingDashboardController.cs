using System.Security.Claims;
using Asp.Versioning;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Helpers;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeLeaveManagementSystem.Controllers;

[ApiController]
[ApiVersion("1.0")]
[ApiVersion("2.0")]
[Route("api/v{version:apiVersion}/reporting-dashboard")]
[Authorize]
public class ReportingDashboardController : ControllerBase
{
    private readonly IReportingDashboardService _service;
    public ReportingDashboardController(IReportingDashboardService service) => _service = service;

    /// <summary>Returns organization summary, department statistics, pending approvals and 12-month trends.</summary>
    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Admin([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate) =>
        Ok(ApiResponse<AdminDashboardResponse>.Ok(await _service.GetAdminDashboardAsync(fromDate, toDate), "Administrator dashboard retrieved successfully."));

    /// <summary>Returns team leave status, upcoming leaves, pending approvals and team balances.</summary>
    [HttpGet("manager")]
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> Manager() =>
        Ok(ApiResponse<ManagerDashboardResponse>.Ok(await _service.GetManagerDashboardAsync(UserId()), "Manager dashboard retrieved successfully."));

    /// <summary>Returns the logged-in employee's balances, history, upcoming approved leaves and recent notifications.</summary>
    [HttpGet("employee")]
    [Authorize(Roles = "Employee")]
    public async Task<IActionResult> Employee() =>
        Ok(ApiResponse<EmployeeDashboardResponse>.Ok(await _service.GetEmployeeDashboardAsync(UserId()), "Employee dashboard retrieved successfully."));

    private int UserId() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var value) ? value : throw new UnauthorizedAccessException("Invalid token.");
}
