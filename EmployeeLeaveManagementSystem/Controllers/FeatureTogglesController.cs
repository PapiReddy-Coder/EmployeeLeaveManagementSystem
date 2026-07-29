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
[Route("api/v{version:apiVersion}/feature-toggles")]
[Authorize(Roles = "Admin")]
public sealed class FeatureTogglesController : ControllerBase
{
    private readonly IFeatureToggleService _service;
    public FeatureTogglesController(IFeatureToggleService service) => _service = service;

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateFeatureToggleRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(request, UserId(), UserName(), CorrelationId(), Ip(), ct);
        return StatusCode(201, ApiResponse<FeatureToggleResponse>.Ok(result, "Feature toggle created successfully.", 201));
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) => Ok(ApiResponse<IReadOnlyList<FeatureToggleResponse>>.Ok(await _service.GetAllAsync(ct)));

    [HttpGet("{key}")]
    public async Task<IActionResult> GetByKey(string key, CancellationToken ct) => Ok(ApiResponse<FeatureToggleResponse>.Ok(await _service.GetByKeyAsync(key, ct)));

    [HttpGet("{key}/status")]
    public async Task<IActionResult> GetStatus(string key, CancellationToken ct) => Ok(ApiResponse<FeatureToggleStatusResponse>.Ok(new FeatureToggleStatusResponse { Key = key, IsEnabled = await _service.IsEnabledAsync(key, false, ct) }));

    [HttpPut("{key}")]
    public async Task<IActionResult> Update(string key, [FromBody] UpdateFeatureToggleRequest request, CancellationToken ct) =>
        Ok(ApiResponse<FeatureToggleResponse>.Ok(await _service.UpdateAsync(key, request, UserId(), UserName(), CorrelationId(), Ip(), ct), "Feature toggle updated successfully."));

    [HttpDelete("{key}")]
    public async Task<IActionResult> Delete(string key, [FromBody] DeleteConfigurationRequest request, CancellationToken ct)
    {
        await _service.DeleteAsync(key, request, UserId(), UserName(), CorrelationId(), Ip(), ct);
        return Ok(ApiResponse<object>.Ok(null, "Feature toggle deleted successfully."));
    }

    private int UserId() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : throw new UnauthorizedAccessException("Invalid token.");
    private string UserName() => User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirstValue(ClaimTypes.Email) ?? "Unknown";
    private string? CorrelationId() => HttpContext.Items["CorrelationId"]?.ToString() ?? HttpContext.TraceIdentifier;
    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
