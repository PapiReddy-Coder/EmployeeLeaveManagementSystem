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
[Route("api/v{version:apiVersion}/workflow-progress")]
[Authorize(Roles = "Admin,Manager,Employee")]
public class WorkflowProgressController : ControllerBase
{
    private readonly IWorkflowEngineService _workflowService;

    public WorkflowProgressController(IWorkflowEngineService workflowService)
    {
        _workflowService = workflowService;
    }

    [HttpGet("leave/{leaveId:int}")]
    public async Task<IActionResult> Get(int leaveId)
    {
        var result = await _workflowService.GetProgressAsync(leaveId);
        return Ok(ApiResponse<WorkflowProgressResponse>.Ok(result, "Workflow progress retrieved successfully."));
    }
}
