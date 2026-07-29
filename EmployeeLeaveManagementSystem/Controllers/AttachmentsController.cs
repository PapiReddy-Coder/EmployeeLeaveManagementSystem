using System.Security.Claims;
using Asp.Versioning;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Helpers;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeLeaveManagementSystem.Controllers;

[ApiController]
[Authorize]
[ApiVersion("1.0")]
[ApiVersion("2.0")]
[Route("api/v{version:apiVersion}/attachments")]
[Produces("application/json")]
public sealed class AttachmentsController : ControllerBase
{
    private readonly ILeaveAttachmentService _service;
    public AttachmentsController(ILeaveAttachmentService service) => _service = service;

    /// <summary>Uploads one or more supporting documents to a pending leave request.</summary>
    [HttpPost("leave/{leaveId:int}")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(104857600)]
    public async Task<IActionResult> Upload(int leaveId, [FromForm] UploadAttachmentsRequest request, CancellationToken ct)
    {
        var data = await _service.UploadAsync(leaveId, request.Files, UserId(), Role(), UserName(), CorrelationId(), Ip(), ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<IReadOnlyList<LeaveAttachmentResponse>>.Ok(data, "Attachments uploaded successfully.", StatusCodes.Status201Created));
    }

    /// <summary>Returns current active attachments for an accessible leave request.</summary>
    [HttpGet("leave/{leaveId:int}")]
    public async Task<IActionResult> GetByLeave(int leaveId, CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyList<LeaveAttachmentResponse>>.Ok(await _service.GetByLeaveAsync(leaveId, UserId(), Role(), ct)));

    /// <summary>Returns attachment metadata.</summary>
    [HttpGet("{attachmentId:int}")]
    public async Task<IActionResult> GetDetails(int attachmentId, CancellationToken ct) =>
        Ok(ApiResponse<LeaveAttachmentResponse>.Ok(await _service.GetDetailsAsync(attachmentId, UserId(), Role(), ct)));

    /// <summary>Returns all retained versions of an attachment.</summary>
    [HttpGet("{attachmentId:int}/versions")]
    public async Task<IActionResult> GetVersions(int attachmentId, CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyList<LeaveAttachmentResponse>>.Ok(await _service.GetVersionsAsync(attachmentId, UserId(), Role(), ct)));

    /// <summary>Securely downloads an attachment and records the successful download in the audit trail.</summary>
    [HttpGet("{attachmentId:int}/download")]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> Download(int attachmentId, CancellationToken ct)
    {
        var result = await _service.DownloadAsync(attachmentId, UserId(), Role(), UserName(), CorrelationId(), Ip(), ct);
        return File(result.Stream, result.ContentType, result.FileName, enableRangeProcessing: true);
    }

    /// <summary>Replaces the current attachment while retaining the previous version.</summary>
    [HttpPut("{attachmentId:int}/replace")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Replace(int attachmentId, [FromForm] ReplaceAttachmentRequest request, CancellationToken ct) =>
        Ok(ApiResponse<LeaveAttachmentResponse>.Ok(await _service.ReplaceAsync(attachmentId, request.File, UserId(), Role(), UserName(), CorrelationId(), Ip(), ct), "Attachment replaced successfully."));

    /// <summary>Soft deletes an attachment. The physical file is retained.</summary>
    [HttpDelete("{attachmentId:int}")]
    public async Task<IActionResult> Delete(int attachmentId, CancellationToken ct)
    {
        await _service.DeleteAsync(attachmentId, UserId(), Role(), UserName(), CorrelationId(), Ip(), ct);
        return Ok(ApiResponse<object>.Ok(null, "Attachment deleted successfully."));
    }

    private int UserId() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : throw new UnauthorizedAccessException("Invalid token.");
    private string Role() => User.FindFirstValue(ClaimTypes.Role) ?? throw new UnauthorizedAccessException("Role claim is missing.");
    private string UserName() => User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirstValue(ClaimTypes.Email) ?? "Unknown";
    private string? CorrelationId() => HttpContext.Items["CorrelationId"]?.ToString() ?? HttpContext.TraceIdentifier;
    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
