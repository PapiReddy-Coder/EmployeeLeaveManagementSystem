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
[Route("api/v{version:apiVersion}/departments")]
[Authorize(Roles = "Admin")]
public class DepartmentsController : ControllerBase
{
    private readonly IDepartmentService _departmentService;

    public DepartmentsController(IDepartmentService departmentService)
    {
        _departmentService = departmentService;
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateDepartmentRequest request)
    {
        var result = await _departmentService.CreateAsync(request);
        return Ok(ApiResponse<DepartmentResponse>.Ok(result, "Department created successfully."));
    }

    [HttpGet]
    [ResponseCache(Duration = 1800, Location = ResponseCacheLocation.Client)]
    public async Task<IActionResult> List([FromQuery] string? search = null, [FromQuery] string sortBy = "name", [FromQuery] string sortDirection = "asc", [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _departmentService.ListAsync();
        if (!string.IsNullOrWhiteSpace(search)) result = result.Where(x => x.DepartmentName.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
        result = (sortBy.ToLowerInvariant(), sortDirection.ToLowerInvariant()) switch
        {
            ("id", "desc") => result.OrderByDescending(x => x.DepartmentId).ToList(),
            ("id", _) => result.OrderBy(x => x.DepartmentId).ToList(),
            ("name", "desc") => result.OrderByDescending(x => x.DepartmentName).ToList(),
            _ => result.OrderBy(x => x.DepartmentName).ToList()
        };
        var requestedVersion = HttpContext.GetRequestedApiVersion()?.MajorVersion ?? 1;
        if (requestedVersion >= 2) return Ok(ApiResponse<PagedResponse<DepartmentResponse>>.Ok(PagedResponse<DepartmentResponse>.Create(result, pageNumber, pageSize), "Departments retrieved successfully."));
        return Ok(ApiResponse<List<DepartmentResponse>>.Ok(result, "Departments retrieved successfully."));
    }
}
