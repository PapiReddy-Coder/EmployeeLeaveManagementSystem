namespace EmployeeLeaveManagementSystem.Configuration;

public sealed class DocumentStorageOptions
{
    public const string SectionName = "DocumentStorage";
    public string StoragePath { get; set; } = "UploadedDocuments";
    public long MaximumFileSizeBytes { get; set; } = 10 * 1024 * 1024;
    public int MaximumAttachmentsPerLeave { get; set; } = 10;
    public string[] AllowedExtensions { get; set; } = [".pdf", ".doc", ".docx", ".jpg", ".jpeg", ".png"];
}
