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
[Route("api/v{version:apiVersion}/carry-forward")]
[Authorize(Roles = "Admin")]
public class CarryForwardController : ControllerBase
{
    private readonly ICarryForwardService _carryForwardService;

    public CarryForwardController(ICarryForwardService carryForwardService)
    {
        _carryForwardService = carryForwardService;
    }

    [HttpPost("process")]
    public async Task<IActionResult> Process(CarryForwardProcessRequest request)
    {
        var result = await _carryForwardService.ProcessCarryForwardAsync(request.FromYear, request.ToYear);
        return Ok(ApiResponse<CarryForwardResultResponse>.Ok(result, "Carry-forward processed successfully."));
    }
}
