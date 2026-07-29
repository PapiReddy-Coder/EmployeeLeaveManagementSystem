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
[Route("api/v{version:apiVersion}/audit-logs")]
[Authorize(Roles = "Admin")]
public class AuditLogsController : ControllerBase
{
    private readonly IAuditService _auditService;

    public AuditLogsController(IAuditService auditService)
    {
        _auditService = auditService;
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int? userId, [FromQuery] string? moduleName, [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, [FromQuery] string sortDirection = "desc", [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _auditService.GetAuditLogsAsync(new AuditLogFilterRequest
        {
            UserId = userId,
            ModuleName = moduleName,
            FromDate = fromDate,
            ToDate = toDate
        });

        result = sortDirection.Equals("asc", StringComparison.OrdinalIgnoreCase) ? result.OrderBy(x => x.CreatedDate).ToList() : result.OrderByDescending(x => x.CreatedDate).ToList();
        var requestedVersion = HttpContext.GetRequestedApiVersion()?.MajorVersion ?? 1;
        if (requestedVersion >= 2) return Ok(ApiResponse<PagedResponse<AuditLogResponse>>.Ok(PagedResponse<AuditLogResponse>.Create(result, pageNumber, pageSize), "Audit logs retrieved successfully."));
        return Ok(ApiResponse<List<AuditLogResponse>>.Ok(result, "Audit logs retrieved successfully."));
    }

    [HttpGet("export/csv")]
    public async Task<IActionResult> ExportCsv([FromQuery] int? userId, [FromQuery] string? moduleName, [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
    {
        var bytes = await _auditService.ExportCsvAsync(new AuditLogFilterRequest { UserId = userId, ModuleName = moduleName, FromDate = fromDate, ToDate = toDate });
        return File(bytes, "text/csv", "audit-logs.csv");
    }

    [HttpGet("export/excel")]
    public async Task<IActionResult> ExportExcel([FromQuery] int? userId, [FromQuery] string? moduleName, [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
    {
        var bytes = await _auditService.ExportExcelAsync(new AuditLogFilterRequest { UserId = userId, ModuleName = moduleName, FromDate = fromDate, ToDate = toDate });
        return File(bytes, "application/vnd.ms-excel", "audit-logs.xls");
    }
}
