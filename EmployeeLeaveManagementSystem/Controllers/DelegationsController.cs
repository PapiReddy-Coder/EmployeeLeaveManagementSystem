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
[Route("api/v{version:apiVersion}/delegations")]
[Authorize(Roles = "Admin,Manager")]
public class DelegationsController : ControllerBase
{
    private readonly IApprovalDelegationService _delegationService;

    public DelegationsController(IApprovalDelegationService delegationService)
    {
        _delegationService = delegationService;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateDelegationRequest request)
    {
        var result = await _delegationService.CreateDelegationAsync(request, GetCurrentUserId(), GetCurrentUserRole());
        return Ok(ApiResponse<DelegationResponse>.Ok(result, "Delegation created successfully."));
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var result = await _delegationService.GetDelegationsAsync();
        return Ok(ApiResponse<List<DelegationResponse>>.Ok(result, "Delegations retrieved successfully."));
    }

    [HttpPut("{id:int}/revoke")]
    public async Task<IActionResult> Revoke(int id)
    {
        await _delegationService.RevokeDelegationAsync(id, GetCurrentUserId(), GetCurrentUserRole());
        return Ok(ApiResponse<object>.Ok(null, "Delegation revoked successfully."));
    }

    private int GetCurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(value)) throw new UnauthorizedAccessException("Invalid token.");
        return Convert.ToInt32(value);
    }

    private string GetCurrentUserRole()
    {
        var value = User.FindFirstValue(ClaimTypes.Role);
        if (string.IsNullOrWhiteSpace(value)) throw new UnauthorizedAccessException("Invalid token role.");
        return value;
    }
}
