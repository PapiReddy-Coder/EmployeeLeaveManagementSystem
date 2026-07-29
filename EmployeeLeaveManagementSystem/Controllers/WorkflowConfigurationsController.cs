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
[Route("api/v{version:apiVersion}/workflow-configurations")]
[Authorize(Roles = "Admin")]
public class WorkflowConfigurationsController : ControllerBase
{
    private readonly IWorkflowEngineService _workflowService;

    public WorkflowConfigurationsController(IWorkflowEngineService workflowService)
    {
        _workflowService = workflowService;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateWorkflowConfigurationRequest request)
    {
        var result = await _workflowService.CreateWorkflowAsync(request);
        return Ok(ApiResponse<WorkflowConfigurationResponse>.Ok(result, "Workflow configuration created successfully."));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] CreateWorkflowConfigurationRequest request)
    {
        var result = await _workflowService.UpdateWorkflowAsync(id, request);
        return Ok(ApiResponse<WorkflowConfigurationResponse>.Ok(result, "Workflow configuration updated successfully."));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _workflowService.DeleteWorkflowAsync(id);
        return Ok(ApiResponse<object>.Ok(null, "Workflow configuration deleted successfully."));
    }

    [HttpGet("active")]
    public async Task<IActionResult> GetActive([FromQuery] string leaveType, [FromQuery] int? departmentId)
    {
        var result = await _workflowService.GetActiveWorkflowAsync(departmentId, leaveType);
        return Ok(ApiResponse<WorkflowConfigurationResponse?>.Ok(result, "Active workflow retrieved successfully."));
    }
}
