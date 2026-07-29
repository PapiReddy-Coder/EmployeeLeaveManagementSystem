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
[Route("api/v{version:apiVersion}/leave-policies")]
[Authorize(Roles = "Admin")]
public class LeavePoliciesController : ControllerBase
{
    private readonly ILeavePolicyEngineService _policyService;

    public LeavePoliciesController(ILeavePolicyEngineService policyService)
    {
        _policyService = policyService;
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateLeavePolicyConfigurationRequest request)
    {
        var result = await _policyService.CreatePolicyAsync(request);
        return Ok(ApiResponse<LeavePolicyConfigurationResponse>.Ok(result, "Leave policy created successfully."));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateLeavePolicyConfigurationRequest request)
    {
        var result = await _policyService.UpdatePolicyAsync(id, request);
        return Ok(ApiResponse<LeavePolicyConfigurationResponse>.Ok(result, "Leave policy updated successfully."));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _policyService.DeletePolicyAsync(id);
        return Ok(ApiResponse<object>.Ok(null, "Leave policy deleted successfully."));
    }

    [HttpGet("active")]
    public async Task<IActionResult> GetActive([FromQuery] string leaveType, [FromQuery] int? departmentId)
    {
        var result = await _policyService.GetActivePolicyAsync(departmentId, leaveType);
        return Ok(ApiResponse<EffectiveLeavePolicyResponse>.Ok(result, "Active policy retrieved successfully."));
    }

    [HttpPost("validate")]
    public async Task<IActionResult> Validate(ValidateLeavePolicyRequest request)
    {
        var result = await _policyService.ValidateLeaveRequestAsync(request.UserId, request.LeaveType, request.FromDate, request.ToDate);
        return Ok(ApiResponse<LeavePolicyValidationResult>.Ok(result, "Leave request validation completed."));
    }
}
