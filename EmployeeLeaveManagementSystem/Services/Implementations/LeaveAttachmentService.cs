using EmployeeLeaveManagementSystem.Configuration;
using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using EmployeeLeaveManagementSystem.Helpers;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public sealed class LeaveAttachmentService : ILeaveAttachmentService
{
    private readonly ApplicationDbContext _context;
    private readonly IFileStorageService _storage;
    private readonly IAuditService _audit;
    private readonly ISystemConfigurationService _configuration;
    private readonly IFeatureToggleService _features;
    private readonly DocumentStorageOptions _fallbackOptions;

    public LeaveAttachmentService(ApplicationDbContext context, IFileStorageService storage, IAuditService audit, ISystemConfigurationService configuration, IFeatureToggleService features, IConfiguration appConfiguration)
    {
        _context = context;
        _storage = storage;
        _audit = audit;
        _configuration = configuration;
        _features = features;
        _fallbackOptions = appConfiguration.GetSection(DocumentStorageOptions.SectionName).Get<DocumentStorageOptions>() ?? new DocumentStorageOptions();
    }

    public async Task<IReadOnlyList<LeaveAttachmentResponse>> UploadAsync(int leaveId, IReadOnlyCollection<IFormFile> files, int userId, string role, string userName, string? correlationId, string? ipAddress, CancellationToken cancellationToken = default)
    {
        if (!await _features.IsEnabledAsync("documentuploads", true, cancellationToken)) throw new FeatureDisabledException("Document upload");
        if (files.Count == 0) throw new ArgumentException("At least one file is required.");
        var leave = await GetLeaveAsync(leaveId, cancellationToken);
        EnsureCanModify(leave, userId, role);
        var currentCount = await _context.LeaveAttachments.CountAsync(x => x.LeaveId == leaveId && x.IsCurrentVersion && !x.IsDeleted, cancellationToken);
        var maximumAttachments = await _configuration.GetValueAsync("document.maximumattachmentsperleave", _fallbackOptions.MaximumAttachmentsPerLeave, cancellationToken);
        if (currentCount + files.Count > maximumAttachments) throw new InvalidOperationException($"A leave request can have a maximum of {maximumAttachments} active attachments.");

        var created = new List<LeaveAttachment>();
        foreach (var file in files)
        {
            await ValidateAsync(file, cancellationToken);
            var saved = await _storage.SaveAsync(file, leaveId, cancellationToken);
            var entity = new LeaveAttachment
            {
                LeaveId = leaveId,
                OriginalFileName = Path.GetFileName(file.FileName),
                StoredFileName = saved.StoredFileName,
                RelativePath = saved.RelativePath,
                FileExtension = Path.GetExtension(file.FileName).ToLowerInvariant(),
                ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
                FileSize = file.Length,
                UploadedBy = userId,
                UploadedDate = DateTime.UtcNow
            };
            _context.LeaveAttachments.Add(entity);
            created.Add(entity);
        }
        await _context.SaveChangesAsync(cancellationToken);
        foreach (var item in created) await AuditAsync("UploadAttachment", item, userId, userName, correlationId, ipAddress, null, ToResponse(item));
        return created.Select(ToResponse).ToList();
    }

    public async Task<IReadOnlyList<LeaveAttachmentResponse>> GetByLeaveAsync(int leaveId, int userId, string role, CancellationToken cancellationToken = default)
    {
        var leave = await GetLeaveAsync(leaveId, cancellationToken);
        await EnsureCanReadAsync(leave, userId, role, cancellationToken);
        var items = await _context.LeaveAttachments.AsNoTracking()
            .Where(x => x.LeaveId == leaveId && x.IsCurrentVersion && !x.IsDeleted)
            .OrderByDescending(x => x.UploadedDate).ToListAsync(cancellationToken);
        return items.Select(ToResponse).ToList();
    }

    public async Task<LeaveAttachmentResponse> GetDetailsAsync(int attachmentId, int userId, string role, CancellationToken cancellationToken = default)
    {
        var item = await GetAttachmentAsync(attachmentId, cancellationToken);
        await EnsureCanReadAsync(item.LeaveRequest, userId, role, cancellationToken);
        return ToResponse(item);
    }

    public async Task<IReadOnlyList<LeaveAttachmentResponse>> GetVersionsAsync(int attachmentId, int userId, string role, CancellationToken cancellationToken = default)
    {
        var item = await GetAttachmentAsync(attachmentId, cancellationToken);
        await EnsureCanReadAsync(item.LeaveRequest, userId, role, cancellationToken);
        var versions = await _context.LeaveAttachments.AsNoTracking().Where(x => x.DocumentGroupId == item.DocumentGroupId)
            .OrderByDescending(x => x.VersionNumber).ToListAsync(cancellationToken);
        return versions.Select(ToResponse).ToList();
    }

    public async Task<AttachmentDownloadResult> DownloadAsync(int attachmentId, int userId, string role, string userName, string? correlationId, string? ipAddress, CancellationToken cancellationToken = default)
    {
        var item = await GetAttachmentAsync(attachmentId, cancellationToken);
        if (item.IsDeleted) throw new KeyNotFoundException("Attachment was deleted.");
        await EnsureCanReadAsync(item.LeaveRequest, userId, role, cancellationToken);
        if (!await _storage.ExistsAsync(item.RelativePath, cancellationToken)) throw new KeyNotFoundException("Physical attachment file was not found.");
        var stream = await _storage.OpenReadAsync(item.RelativePath, cancellationToken);
        await AuditAsync("DownloadAttachment", item, userId, userName, correlationId, ipAddress, null, new { item.OriginalFileName, item.LeaveId, DownloadedAt = DateTime.UtcNow });
        return new AttachmentDownloadResult(stream, item.ContentType, item.OriginalFileName);
    }

    public async Task<LeaveAttachmentResponse> ReplaceAsync(int attachmentId, IFormFile file, int userId, string role, string userName, string? correlationId, string? ipAddress, CancellationToken cancellationToken = default)
    {
        if (!await _features.IsEnabledAsync("documentuploads", true, cancellationToken)) throw new FeatureDisabledException("Document upload");
        await ValidateAsync(file, cancellationToken);
        var current = await GetAttachmentAsync(attachmentId, cancellationToken);
        if (!current.IsCurrentVersion || current.IsDeleted) throw new InvalidOperationException("Only the current active version can be replaced.");
        EnsureCanModify(current.LeaveRequest, userId, role);
        var saved = await _storage.SaveAsync(file, current.LeaveId, cancellationToken);
        current.IsCurrentVersion = false;
        var replacement = new LeaveAttachment
        {
            DocumentGroupId = current.DocumentGroupId,
            LeaveId = current.LeaveId,
            OriginalFileName = Path.GetFileName(file.FileName),
            StoredFileName = saved.StoredFileName,
            RelativePath = saved.RelativePath,
            FileExtension = Path.GetExtension(file.FileName).ToLowerInvariant(),
            ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
            FileSize = file.Length,
            VersionNumber = current.VersionNumber + 1,
            IsCurrentVersion = true,
            UploadedBy = userId,
            UploadedDate = DateTime.UtcNow,
            ReplacedAttachmentId = current.LeaveAttachmentId
        };
        _context.LeaveAttachments.Add(replacement);
        await _context.SaveChangesAsync(cancellationToken);
        await AuditAsync("ReplaceAttachment", replacement, userId, userName, correlationId, ipAddress, ToResponse(current), ToResponse(replacement));
        return ToResponse(replacement);
    }

    public async Task DeleteAsync(int attachmentId, int userId, string role, string userName, string? correlationId, string? ipAddress, CancellationToken cancellationToken = default)
    {
        var item = await GetAttachmentAsync(attachmentId, cancellationToken);
        if (item.IsDeleted) return;
        EnsureCanModify(item.LeaveRequest, userId, role);
        item.IsDeleted = true;
        item.IsCurrentVersion = false;
        item.DeletedBy = userId;
        item.DeletedDate = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
        await AuditAsync("DeleteAttachment", item, userId, userName, correlationId, ipAddress, ToResponse(item), new { item.LeaveAttachmentId, item.IsDeleted, item.DeletedDate });
    }

    private async Task<LeaveRequest> GetLeaveAsync(int leaveId, CancellationToken ct) =>
        await _context.LeaveRequests.FirstOrDefaultAsync(x => x.LeaveId == leaveId, ct) ?? throw new KeyNotFoundException("Leave request not found.");

    private async Task<LeaveAttachment> GetAttachmentAsync(int id, CancellationToken ct) =>
        await _context.LeaveAttachments.Include(x => x.LeaveRequest).FirstOrDefaultAsync(x => x.LeaveAttachmentId == id, ct) ?? throw new KeyNotFoundException("Attachment not found.");

    private void EnsureCanModify(LeaveRequest leave, int userId, string role)
    {
        if (!string.Equals(leave.Status, "Pending", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Attachments are read-only when the leave request is not Pending.");
        if (role.Equals("Admin", StringComparison.OrdinalIgnoreCase)) return;
        if (!role.Equals("Employee", StringComparison.OrdinalIgnoreCase) || leave.UserId != userId) throw new UnauthorizedAccessException("You are not authorized to modify attachments for this leave request.");
    }

    private async Task EnsureCanReadAsync(LeaveRequest leave, int userId, string role, CancellationToken ct)
    {
        if (role.Equals("Admin", StringComparison.OrdinalIgnoreCase)) return;
        if (role.Equals("Employee", StringComparison.OrdinalIgnoreCase) && leave.UserId == userId) return;
        if (role.Equals("Manager", StringComparison.OrdinalIgnoreCase))
        {
            if (leave.ManagerId == userId) return;
            if (await _context.LeaveApprovalSteps.AnyAsync(x => x.LeaveId == leave.LeaveId && (x.ApproverUserId == userId || x.OriginalApproverUserId == userId), ct)) return;
            var today = DateTime.UtcNow.Date;
            if (leave.ManagerId.HasValue && await _context.ApprovalDelegations.AnyAsync(x => x.FromManagerId == leave.ManagerId && x.ToManagerId == userId && x.Status == "Active" && x.StartDate <= today && x.EndDate >= today, ct)) return;
        }
        throw new UnauthorizedAccessException("You are not authorized to access attachments for this leave request.");
    }

    private async Task ValidateAsync(IFormFile file, CancellationToken ct)
    {
        if (file == null || file.Length == 0) throw new ArgumentException("The uploaded file is empty.");
        var maximumFileSize = await _configuration.GetValueAsync("document.maximumfilesizebytes", _fallbackOptions.MaximumFileSizeBytes, ct);
        var allowedExtensions = await _configuration.GetValueAsync("document.allowedextensions", _fallbackOptions.AllowedExtensions.ToArray(), ct);
        if (file.Length > maximumFileSize) throw new ArgumentException($"File size exceeds the configured limit of {maximumFileSize / 1024 / 1024} MB.");
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase)) throw new ArgumentException($"File type '{extension}' is not allowed.");
        if (Path.GetFileName(file.FileName) != file.FileName) throw new ArgumentException("Invalid file name.");
    }

    private Task AuditAsync(string action, LeaveAttachment item, int userId, string userName, string? requestId, string? ip, object? previous, object? updated) => _audit.LogAsync(new AuditCreateRequest
    {
        UserId = userId, UserName = userName, ModuleName = "DocumentManagement", ActionName = action,
        EntityName = "LeaveAttachment", EntityId = item.LeaveAttachmentId.ToString(), PreviousValues = previous, UpdatedValues = updated,
        RequestIdentifier = requestId, IpAddress = ip
    });

    private static LeaveAttachmentResponse ToResponse(LeaveAttachment x) => new()
    {
        AttachmentId = x.LeaveAttachmentId, DocumentGroupId = x.DocumentGroupId, LeaveId = x.LeaveId,
        OriginalFileName = x.OriginalFileName, ContentType = x.ContentType, FileSize = x.FileSize,
        VersionNumber = x.VersionNumber, IsCurrentVersion = x.IsCurrentVersion, IsDeleted = x.IsDeleted,
        UploadedBy = x.UploadedBy, UploadedDate = x.UploadedDate
    };
}
