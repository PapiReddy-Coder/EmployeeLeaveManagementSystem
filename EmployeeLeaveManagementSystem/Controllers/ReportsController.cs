using System.Security.Claims;
using Asp.Versioning;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Helpers;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EmployeeLeaveManagementSystem.Controllers;

[ApiController]
[ApiVersion("1.0")]
[ApiVersion("2.0")]
[Route("api/v{version:apiVersion}/reports")]
[Authorize(Roles = "Admin")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _service;
    public ReportsController(IReportService service) => _service = service;

    /// <summary>Generates an Excel or CSV report on demand and stores its metadata.</summary>
    [HttpPost("generate")]
    [EnableRateLimiting("ReportGenerationPolicy")]
    public async Task<IActionResult> Generate([FromBody] GenerateReportRequest request) =>
        Ok(ApiResponse<GeneratedReportResponse>.Ok(await _service.GenerateAsync(request, UserId(), UserNameValue()), "Report generated successfully."));

    /// <summary>Regenerates a previously generated report using its stored filters.</summary>
    [HttpPost("{reportId:long}/regenerate")]
    [EnableRateLimiting("ReportGenerationPolicy")]
    public async Task<IActionResult> Regenerate(long reportId) =>
        Ok(ApiResponse<GeneratedReportResponse>.Ok(await _service.RegenerateAsync(reportId, UserId(), UserNameValue()), "Report regenerated successfully."));

    /// <summary>Returns paginated generated-report history and metadata.</summary>
    [HttpGet]
    public async Task<IActionResult> History([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? reportType = null, [FromQuery] string? status = null) =>
        Ok(ApiResponse<PagedReportHistoryResponse>.Ok(await _service.GetHistoryAsync(pageNumber, pageSize, reportType, status), "Generated reports retrieved successfully."));

    /// <summary>Returns metadata for one generated report.</summary>
    [HttpGet("{reportId:long}")]
    public async Task<IActionResult> Get(long reportId) =>
        Ok(ApiResponse<GeneratedReportResponse>.Ok(await _service.GetByIdAsync(reportId), "Generated report retrieved successfully."));

    /// <summary>Downloads the stored Excel or CSV file.</summary>
    [HttpGet("{reportId:long}/download")]
    public async Task<IActionResult> Download(long reportId)
    {
        var result = await _service.DownloadAsync(reportId);
        return File(result.Content, result.ContentType, result.FileName);
    }

    /// <summary>Deletes the physical file and soft-deletes report metadata.</summary>
    [HttpDelete("{reportId:long}")]
    public async Task<IActionResult> Delete(long reportId)
    {
        await _service.DeleteAsync(reportId, UserId());
        return Ok(ApiResponse<object>.Ok(null, "Generated report deleted successfully."));
    }

    private int UserId() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var value) ? value : throw new UnauthorizedAccessException("Invalid token.");
    private string UserNameValue() => User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirstValue(ClaimTypes.Email) ?? "Admin";
}
