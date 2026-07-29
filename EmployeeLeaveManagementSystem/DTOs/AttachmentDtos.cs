using Microsoft.AspNetCore.Http;

namespace EmployeeLeaveManagementSystem.DTOs;

public sealed class UploadAttachmentsRequest
{
    public List<IFormFile> Files { get; set; } = [];
}

public sealed class ReplaceAttachmentRequest
{
    public IFormFile File { get; set; } = null!;
}

public sealed class LeaveAttachmentResponse
{
    public int AttachmentId { get; set; }
    public Guid DocumentGroupId { get; set; }
    public int LeaveId { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public int VersionNumber { get; set; }
    public bool IsCurrentVersion { get; set; }
    public bool IsDeleted { get; set; }
    public int UploadedBy { get; set; }
    public DateTime UploadedDate { get; set; }
}

public sealed record AttachmentDownloadResult(Stream Stream, string ContentType, string FileName);
