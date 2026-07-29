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
public class LeaveController : ControllerBase
{
    private readonly ILeaveService _leaveService;
    private readonly ILogger<LeaveController> _logger;

    public LeaveController(ILeaveService leaveService, ILogger<LeaveController> logger)
    {
        _leaveService = leaveService;
        _logger = logger;
    }

    /// <summary>
    /// Apply for leave. Validates notice period, overlap, weekend-excluded days, and balance before submission.
    /// </summary>
    [HttpPost("apply")]
    [Authorize(Roles = "Employee,Manager,Admin")]
    public async Task<IActionResult> ApplyLeave([FromBody] ApplyLeaveRequest request)
    {
        var userId = GetCurrentUserId();
        var result = await _leaveService.ApplyLeaveAsync(userId, request);
        _logger.LogInformation("Leave applied. LeaveId: {LeaveId}, UserId: {UserId}", result.LeaveId, userId);
        return Ok(ApiResponse<ApplyLeaveResponse>.Ok(result, "Leave request submitted successfully."));
    }

    /// <summary>
    /// View leave history. Employee sees own records, Manager sees own and team records, Admin sees all records.
    /// </summary>
    [HttpGet("history")]
    [Authorize(Roles = "Employee,Manager,Admin")]
    public async Task<IActionResult> GetLeaveHistory()
    {
        var userId = GetCurrentUserId();
        var role = GetCurrentUserRole();
        var result = await _leaveService.GetLeaveHistoryAsync(userId, role);
        return Ok(ApiResponse<List<LeaveHistoryResponse>>.Ok(result, "Leave history retrieved successfully."));
    }

    /// <summary>
    /// Cancel a pending leave request. Only the employee who applied can cancel it.
    /// </summary>
    [HttpPut("cancel/{leaveId:int}")]
    [Authorize(Roles = "Employee,Manager,Admin")]
    public async Task<IActionResult> CancelPendingLeave(int leaveId, [FromBody] CancelLeaveRequest request)
    {
        var userId = GetCurrentUserId();
        var result = await _leaveService.CancelPendingLeaveAsync(userId, leaveId, request);
        _logger.LogInformation("Leave cancelled. LeaveId: {LeaveId}, UserId: {UserId}", leaveId, userId);
        return Ok(ApiResponse<LeaveHistoryResponse>.Ok(result, "Leave request cancelled successfully."));
    }

    /// <summary>
    /// View current leave balance for the logged-in user.
    /// </summary>
    [HttpGet("balance")]
    [Authorize(Roles = "Employee,Manager,Admin")]
    public async Task<IActionResult> GetCurrentLeaveBalance()
    {
        var userId = GetCurrentUserId();
        var result = await _leaveService.GetCurrentLeaveBalanceAsync(userId);
        return Ok(ApiResponse<List<LeaveBalanceResponse>>.Ok(result, "Leave balance retrieved successfully."));
    }

    /// <summary>
    /// Manager views pending leave requests for assigned team members. Admin sees all pending requests.
    /// </summary>
    [HttpGet("pending-team")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> GetPendingRequestsForTeam()
    {
        var userId = GetCurrentUserId();
        var role = GetCurrentUserRole();
        var result = await _leaveService.GetPendingRequestsForTeamAsync(userId, role);
        return Ok(ApiResponse<List<LeaveHistoryResponse>>.Ok(result, "Pending leave requests retrieved successfully."));
    }

    /// <summary>
    /// Approves a pending leave request. Balance is deducted only after approval.
    /// </summary>
    [HttpPut("approve/{leaveId:int}")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> ApproveLeave(int leaveId, [FromBody] LeaveDecisionRequest request)
    {
        var userId = GetCurrentUserId();
        var role = GetCurrentUserRole();
        var result = await _leaveService.ApproveLeaveAsync(leaveId, userId, role, request);
        _logger.LogInformation("Leave approved. LeaveId: {LeaveId}, ApprovedBy: {ApprovedBy}", leaveId, userId);
        return Ok(ApiResponse<LeaveHistoryResponse>.Ok(result, "Leave approved successfully."));
    }

    /// <summary>
    /// Rejects a pending leave request and stores manager/admin remarks.
    /// </summary>
    [HttpPut("reject/{leaveId:int}")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> RejectLeave(int leaveId, [FromBody] LeaveDecisionRequest request)
    {
        var userId = GetCurrentUserId();
        var role = GetCurrentUserRole();
        var result = await _leaveService.RejectLeaveAsync(leaveId, userId, role, request);
        _logger.LogInformation("Leave rejected. LeaveId: {LeaveId}, RejectedBy: {RejectedBy}", leaveId, userId);
        return Ok(ApiResponse<LeaveHistoryResponse>.Ok(result, "Leave rejected successfully."));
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
