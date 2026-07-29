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
[Route("api/v{version:apiVersion}/system-configurations")]
[Authorize(Roles = "Admin")]
public sealed class SystemConfigurationsController : ControllerBase
{
    private readonly ISystemConfigurationService _service;
    public SystemConfigurationsController(ISystemConfigurationService service) => _service = service;

    /// <summary>Creates a database-backed application configuration.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSystemConfigurationRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(request, UserId(), UserName(), CorrelationId(), Ip(), ct);
        return StatusCode(201, ApiResponse<SystemConfigurationResponse>.Ok(result, "Configuration created successfully.", 201));
    }

    /// <summary>Returns all active system configurations.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) => Ok(ApiResponse<IReadOnlyList<SystemConfigurationResponse>>.Ok(await _service.GetAllAsync(ct)));

    /// <summary>Returns a configuration by identifier.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct) => Ok(ApiResponse<SystemConfigurationResponse>.Ok(await _service.GetByIdAsync(id, ct)));

    /// <summary>Updates a configuration and immediately invalidates its cache entry.</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateSystemConfigurationRequest request, CancellationToken ct) =>
        Ok(ApiResponse<SystemConfigurationResponse>.Ok(await _service.UpdateAsync(id, request, UserId(), UserName(), CorrelationId(), Ip(), ct), "Configuration updated successfully."));

    /// <summary>Soft deletes a configuration while retaining its change history.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, [FromBody] DeleteConfigurationRequest request, CancellationToken ct)
    {
        await _service.DeleteAsync(id, request, UserId(), UserName(), CorrelationId(), Ip(), ct);
        return Ok(ApiResponse<object>.Ok(null, "Configuration deleted successfully."));
    }

    /// <summary>Returns configuration and feature-toggle change history.</summary>
    [HttpGet("history")]
    public async Task<IActionResult> History([FromQuery] string? key, CancellationToken ct) => Ok(ApiResponse<IReadOnlyList<ConfigurationHistoryResponse>>.Ok(await _service.GetHistoryAsync(key, ct)));

    private int UserId() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : throw new UnauthorizedAccessException("Invalid token.");
    private string UserName() => User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirstValue(ClaimTypes.Email) ?? "Unknown";
    private string? CorrelationId() => HttpContext.Items["CorrelationId"]?.ToString() ?? HttpContext.TraceIdentifier;
    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
