using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeLeaveManagementSystem.Models;

public class LeaveAttachment
{
    public int LeaveAttachmentId { get; set; }
    public Guid DocumentGroupId { get; set; } = Guid.NewGuid();
    public int LeaveId { get; set; }
    [Required, MaxLength(260)] public string OriginalFileName { get; set; } = string.Empty;
    [Required, MaxLength(260)] public string StoredFileName { get; set; } = string.Empty;
    [Required, MaxLength(1000)] public string RelativePath { get; set; } = string.Empty;
    [Required, MaxLength(20)] public string FileExtension { get; set; } = string.Empty;
    [Required, MaxLength(150)] public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public int VersionNumber { get; set; } = 1;
    public bool IsCurrentVersion { get; set; } = true;
    public bool IsDeleted { get; set; }
    public int UploadedBy { get; set; }
    public DateTime UploadedDate { get; set; } = DateTime.UtcNow;
    public int? ReplacedAttachmentId { get; set; }
    public int? DeletedBy { get; set; }
    public DateTime? DeletedDate { get; set; }
    [ForeignKey(nameof(LeaveId))] public LeaveRequest LeaveRequest { get; set; } = null!;
    [ForeignKey(nameof(UploadedBy))] public User UploadedByUser { get; set; } = null!;
}
