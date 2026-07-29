using System.IO.Compression;
using System.Security;
using System.Text;
using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class EmployeeSelfServiceService : IEmployeeSelfServiceService
{
    private const long MaxProfilePictureBytes = 2 * 1024 * 1024;
    private static readonly HashSet<string> AllowedProfileExtensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png" };
    private readonly ApplicationDbContext _context;
    private readonly IProfilePictureStorageService _profileStorage;
    private readonly IPasswordPolicyService _passwordPolicy;
    private readonly IAuditService _audit;

    public EmployeeSelfServiceService(ApplicationDbContext context, IProfilePictureStorageService profileStorage, IPasswordPolicyService passwordPolicy, IAuditService audit)
    {
        _context = context;
        _profileStorage = profileStorage;
        _passwordPolicy = passwordPolicy;
        _audit = audit;
    }

    public async Task<EmployeeProfileResponse> GetProfileAsync(int userId)
    {
        var user = await GetActiveUserAsync(userId);
        var profile = await _context.EmployeeProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId);
        return MapProfile(user, profile);
    }

    public async Task<EmployeeProfileResponse> UpdatePersonalInformationAsync(int userId, UpdatePersonalInformationRequest request, string? ipAddress)
    {
        var user = await GetActiveUserAsync(userId);
        ValidateDateOfBirth(request.DateOfBirth);
        var profile = await EnsureProfileAsync(userId);
        var old = new { profile.DateOfBirth, profile.EmergencyContactName };
        profile.DateOfBirth = request.DateOfBirth?.Date;
        profile.EmergencyContactName = Clean(request.EmergencyContactName);
        profile.UpdatedDate = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        await AuditAsync(user, "Profile Updated", "EmployeeProfile", profile.EmployeeProfileId.ToString(), old, new { profile.DateOfBirth, profile.EmergencyContactName }, ipAddress);
        return MapProfile(user, profile);
    }

    public async Task<EmployeeProfileResponse> UpdateContactInformationAsync(int userId, UpdateContactInformationRequest request, string? ipAddress)
    {
        var user = await GetActiveUserAsync(userId);
        var profile = await EnsureProfileAsync(userId);
        var old = new { profile.PhoneNumber, profile.Address, profile.EmergencyContactPhone };
        profile.PhoneNumber = Clean(request.PhoneNumber);
        profile.Address = Clean(request.Address);
        profile.EmergencyContactPhone = Clean(request.EmergencyContactPhone);
        profile.UpdatedDate = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        await AuditAsync(user, "Contact Details Updated", "EmployeeProfile", profile.EmployeeProfileId.ToString(), old, new { profile.PhoneNumber, profile.Address, profile.EmergencyContactPhone }, ipAddress);
        return MapProfile(user, profile);
    }

    public async Task<ProfilePictureResponse> UploadProfilePictureAsync(
        int userId,
        IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            throw new ArgumentException("A profile picture is required.");
        }

        if (file.Length > MaxProfilePictureBytes)
        {
            throw new ArgumentException(
                "Profile picture must not exceed 2 MB.");
        }

        var extension = Path.GetExtension(file.FileName);

        if (string.IsNullOrWhiteSpace(extension) ||
            !AllowedProfileExtensions.Contains(extension))
        {
            throw new ArgumentException(
                "Only .jpg, .jpeg, and .png profile pictures are allowed.");
        }

        string[] allowedContentTypes =
        {
        "image/jpeg",
        "image/png"
    };

        if (!allowedContentTypes.Contains(
                file.ContentType,
                StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Invalid profile picture content type.");
        }

        var user = await GetActiveUserAsync(userId);
        var profile = await EnsureProfileAsync(userId);

        var previousPath = profile.ProfilePicturePath;

        var saved = await _profileStorage.SaveAsync(
            file,
            userId,
            CancellationToken.None);

        profile.ProfilePicturePath = saved.RelativePath;
        profile.ProfilePictureFileName = Path.GetFileName(file.FileName);
        profile.ProfilePictureContentType = file.ContentType;
        profile.UpdatedDate = DateTime.UtcNow;

        await _context.SaveChangesAsync(CancellationToken.None);

        if (!string.IsNullOrWhiteSpace(previousPath))
        {
            await _profileStorage.DeleteAsync(
                previousPath,
                CancellationToken.None);
        }

        var action = string.IsNullOrWhiteSpace(previousPath)
            ? "Profile Picture Uploaded"
            : "Profile Picture Replaced";

        await AuditAsync(
            user,
            action,
            "EmployeeProfile",
            profile.EmployeeProfileId.ToString(),
            null,
            new
            {
                profile.ProfilePictureFileName
            },
            null);

        return new ProfilePictureResponse
        {
            FileName = profile.ProfilePictureFileName ?? string.Empty,
            ContentType = profile.ProfilePictureContentType ?? string.Empty,
            RelativePath = profile.ProfilePicturePath ?? string.Empty
        };
    }

    public async Task<(Stream Stream, string ContentType, string FileName)> GetProfilePictureAsync(int userId, CancellationToken cancellationToken = default)
    {
        await GetActiveUserAsync(userId);
        var profile = await _context.EmployeeProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        if (profile == null || string.IsNullOrWhiteSpace(profile.ProfilePicturePath)) throw new KeyNotFoundException("Profile picture not found.");
        var stream = await _profileStorage.OpenReadAsync(profile.ProfilePicturePath, cancellationToken);
        return (stream, profile.ProfilePictureContentType ?? "application/octet-stream", profile.ProfilePictureFileName ?? "profile-picture");
    }

    public async Task<EmploymentDetailsResponse> GetEmploymentDetailsAsync(int userId)
    {
        var user = await _context.Users.AsNoTracking().Include(x => x.Department).Include(x => x.Manager).FirstOrDefaultAsync(x => x.UserId == userId && x.IsActive)
            ?? throw new KeyNotFoundException("Active user not found.");
        var profile = await _context.EmployeeProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId);
        return new EmploymentDetailsResponse
        {
            EmployeeId = user.UserId, EmployeeCode = profile?.EmployeeCode, OfficialEmail = user.Email,
            Department = user.Department?.DepartmentName, Designation = profile?.Designation, Manager = user.Manager?.FullName,
            DateOfJoining = profile?.DateOfJoining, EmploymentType = profile?.EmploymentType, WorkLocation = profile?.WorkLocation,
            Role = user.Role, EmploymentStatus = user.IsActive ? "Active" : "Inactive"
        };
    }

    public async Task<SelfServiceDashboardResponse> GetDashboardAsync(int userId, string role)
    {
        await GetActiveUserAsync(userId);
        var today = DateTime.UtcNow.Date;
        var result = new SelfServiceDashboardResponse
        {
            LeaveBalanceSummary = await _context.LeaveBalances.AsNoTracking().Where(x => x.UserId == userId).OrderBy(x => x.LeaveType)
                .Select(x => new DashboardLeaveBalanceItem { LeaveType = x.LeaveType, TotalCredited = x.TotalCredited, Used = x.Used, AvailableBalance = x.AvailableBalance }).ToListAsync(),
            RecentLeaveRequests = await _context.LeaveRequests.AsNoTracking().Where(x => x.UserId == userId).OrderByDescending(x => x.CreatedDate).Take(5).Select(MapLeaveExpression()).ToListAsync(),
            PendingLeaveRequests = await _context.LeaveRequests.AsNoTracking().Where(x => x.UserId == userId && x.Status == "Pending").OrderByDescending(x => x.CreatedDate).Select(MapLeaveExpression()).ToListAsync(),
            UpcomingApprovedLeaves = await _context.LeaveRequests.AsNoTracking().Where(x => x.UserId == userId && x.Status == "Approved" && x.ToDate >= today).OrderBy(x => x.FromDate).Select(MapLeaveExpression()).ToListAsync(),
            RecentNotifications = await _context.Notifications.AsNoTracking().Where(x => x.UserId == userId).OrderByDescending(x => x.CreatedDate).Take(5)
                .Select(x => new DashboardNotificationItem { NotificationId = x.NotificationId, Title = x.Title, Message = x.Message, IsRead = x.IsRead, CreatedDate = x.CreatedDate }).ToListAsync()
        };
        if (role.Equals("Manager", StringComparison.OrdinalIgnoreCase) || role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
        {
            result.PendingApprovals = await _context.LeaveApprovalSteps.AsNoTracking()
                .Where(x => x.ApproverUserId == userId && x.Status == "Pending")
                .Join(_context.LeaveRequests, step => step.LeaveId, leave => leave.LeaveId, (step, leave) => new { step, leave })
                .Join(_context.Users, x => x.leave.UserId, u => u.UserId, (x, u) => new SelfServicePendingApprovalItem
                { LeaveId = x.leave.LeaveId, EmployeeUserId = u.UserId, EmployeeName = u.FullName, LeaveType = x.leave.LeaveType, FromDate = x.leave.FromDate, ToDate = x.leave.ToDate, ApprovalLevel = x.step.LevelNumber })
                .ToListAsync();
        }
        return result;
    }

    public async Task ChangePasswordAsync(int userId, ChangePasswordRequest request, string? ipAddress)
    {
        var user = await GetActiveUserAsync(userId);
        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash)) throw new UnauthorizedAccessException("Current password is incorrect.");
        if (request.NewPassword != request.ConfirmNewPassword) throw new ArgumentException("Password confirmation must match the new password.");
        if (BCrypt.Net.BCrypt.Verify(request.NewPassword, user.PasswordHash)) throw new ArgumentException("New password must be different from the current password.");
        await _passwordPolicy.ValidateAsync(request.NewPassword);
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.UpdatedDate = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        await AuditAsync(user, "Password Changed", "User", user.UserId.ToString(), null, new { Changed = true }, ipAddress);
    }

    public async Task<EmployeeProfileSettingsResponse> GetProfileSettingsAsync(int userId)
    {
        await GetActiveUserAsync(userId);
        return MapSettings(await EnsureSettingsAsync(userId));
    }

    public async Task<EmployeeProfileSettingsResponse> UpdateProfileSettingsAsync(int userId, UpdateEmployeeProfileSettingsRequest request, string? ipAddress)
    {
        var user = await GetActiveUserAsync(userId);
        try { _ = TimeZoneInfo.FindSystemTimeZoneById(request.TimeZone); } catch { throw new ArgumentException("Invalid time zone identifier."); }
        var settings = await EnsureSettingsAsync(userId);
        var old = new { settings.Language, settings.TimeZone, settings.DateFormat, settings.Theme };
        settings.Language = request.Language.Trim(); settings.TimeZone = request.TimeZone.Trim(); settings.DateFormat = request.DateFormat; settings.Theme = request.Theme; settings.UpdatedDate = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        await AuditAsync(user, "Profile Settings Updated", "EmployeeProfileSetting", settings.EmployeeProfileSettingId.ToString(), old, MapSettings(settings), ipAddress);
        return MapSettings(settings);
    }

    public async Task<List<LoginHistoryResponse>> GetLoginHistoryAsync(int userId, int pageNumber, int pageSize)
    {
        await GetActiveUserAsync(userId);
        if (pageNumber < 1 || pageSize is < 1 or > 100) throw new ArgumentException("Invalid pagination values.");
        return await _context.LoginHistories.AsNoTracking().Where(x => x.UserId == userId).OrderByDescending(x => x.LoginDate)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .Select(x => new LoginHistoryResponse { LoginHistoryId = x.LoginHistoryId, IsSuccessful = x.IsSuccessful, LoginDate = x.LoginDate, IpAddress = x.IpAddress, BrowserOrDevice = x.UserAgent, FailureReason = x.FailureReason }).ToListAsync();
    }

    public async Task<SelfServiceLeaveHistoryResponse> SearchLeaveHistoryAsync(int userId, LeaveHistorySearchRequest request)
    {
        await GetActiveUserAsync(userId); ValidateLeaveHistoryFilter(request);
        var query = BuildLeaveQuery(userId, request);
        var total = await query.CountAsync();
        var items = await query.OrderByDescending(x => x.CreatedDate).Skip((request.PageNumber - 1) * request.PageSize).Take(request.PageSize)
            .Select(x => new SelfServiceLeaveHistoryItem { LeaveId = x.LeaveId, LeaveType = x.LeaveType, FromDate = x.FromDate, ToDate = x.ToDate, TotalDays = x.TotalDays, Status = x.Status, AppliedDate = x.CreatedDate, Reason = x.Reason, ManagerRemarks = x.ManagerRemarks }).ToListAsync();
        return new SelfServiceLeaveHistoryResponse { PageNumber = request.PageNumber, PageSize = request.PageSize, TotalRecords = total, TotalPages = (int)Math.Ceiling(total / (double)request.PageSize), Items = items };
    }

    public async Task<byte[]> ExportLeaveHistoryCsvAsync(int userId, LeaveHistorySearchRequest request, string? ipAddress)
    {
        var rows = await GetExportRowsAsync(userId, request); var bytes = BuildCsv(rows);
        await AuditExportAsync(userId, "CSV", request, rows.Count, ipAddress); return bytes;
    }
    public async Task<byte[]> ExportLeaveHistoryExcelAsync(int userId, LeaveHistorySearchRequest request, string? ipAddress)
    {
        var rows = await GetExportRowsAsync(userId, request); var bytes = BuildXlsx(rows);
        await AuditExportAsync(userId, "Excel", request, rows.Count, ipAddress); return bytes;
    }

    private async Task<List<SelfServiceLeaveHistoryItem>> GetExportRowsAsync(int userId, LeaveHistorySearchRequest request)
    {
        await GetActiveUserAsync(userId); ValidateLeaveHistoryFilter(request);
        return await BuildLeaveQuery(userId, request).OrderByDescending(x => x.CreatedDate).Select(x => new SelfServiceLeaveHistoryItem
        { LeaveId = x.LeaveId, LeaveType = x.LeaveType, FromDate = x.FromDate, ToDate = x.ToDate, TotalDays = x.TotalDays, Status = x.Status, AppliedDate = x.CreatedDate, Reason = x.Reason, ManagerRemarks = x.ManagerRemarks }).ToListAsync();
    }

    private IQueryable<LeaveRequest> BuildLeaveQuery(int userId, LeaveHistorySearchRequest request)
    {
        var q = _context.LeaveRequests.AsNoTracking().Where(x => x.UserId == userId);
        if (request.FromDate.HasValue) q = q.Where(x => x.ToDate >= request.FromDate.Value.Date);
        if (request.ToDate.HasValue) q = q.Where(x => x.FromDate <= request.ToDate.Value.Date);
        if (!string.IsNullOrWhiteSpace(request.LeaveType)) q = q.Where(x => x.LeaveType == request.LeaveType.Trim());
        if (!string.IsNullOrWhiteSpace(request.Status)) q = q.Where(x => x.Status == request.Status.Trim());
        return q;
    }

    private static void ValidateLeaveHistoryFilter(LeaveHistorySearchRequest request)
    {
        if (request.FromDate.HasValue && request.ToDate.HasValue && request.FromDate.Value.Date > request.ToDate.Value.Date) throw new ArgumentException("From date cannot be later than to date.");
        if (request.FromDate.HasValue && request.ToDate.HasValue && request.ToDate.Value.Date > request.FromDate.Value.Date.AddYears(1)) throw new ArgumentException("Export/search date range cannot exceed one year.");
    }
    private static void ValidateDateOfBirth(DateTime? dob)
    {
        if (!dob.HasValue) return;
        var date = dob.Value.Date; var today = DateTime.UtcNow.Date;
        var age = today.Year - date.Year - (date > today.AddYears(-(today.Year - date.Year)) ? 1 : 0);
        if (date > today || age < 18 || age > 100) throw new ArgumentException("Date of birth must represent a reasonable age of at least 18 years.");
    }
    private async Task<User> GetActiveUserAsync(int userId) => await _context.Users.FirstOrDefaultAsync(x => x.UserId == userId && x.IsActive) ?? throw new KeyNotFoundException("Active user not found.");
    private async Task<EmployeeProfile> EnsureProfileAsync(int userId)
    {
        var profile = await _context.EmployeeProfiles.FirstOrDefaultAsync(x => x.UserId == userId);
        if (profile != null) return profile;
        profile = new EmployeeProfile { UserId = userId, CreatedDate = DateTime.UtcNow }; _context.EmployeeProfiles.Add(profile); await _context.SaveChangesAsync(); return profile;
    }
    private async Task<EmployeeProfileSetting> EnsureSettingsAsync(int userId)
    {
        var s = await _context.EmployeeProfileSettings.FirstOrDefaultAsync(x => x.UserId == userId);
        if (s != null) return s;
        s = new EmployeeProfileSetting { UserId = userId }; _context.EmployeeProfileSettings.Add(s); await _context.SaveChangesAsync(); return s;
    }
    private async Task AuditAsync(User user, string action, string entity, string id, object? oldValues, object? newValues, string? ip) => await _audit.LogAsync(new AuditCreateRequest { UserId = user.UserId, UserName = user.FullName, ModuleName = "EmployeeSelfService", ActionName = action, EntityName = entity, EntityId = id, PreviousValues = oldValues, UpdatedValues = newValues, IpAddress = ip });
    private async Task AuditExportAsync(int userId, string format, LeaveHistorySearchRequest request, int count, string? ip)
    { var user = await GetActiveUserAsync(userId); await AuditAsync(user, "Leave History Exported", "LeaveRequest", null!, null, new { Format = format, request.FromDate, request.ToDate, request.LeaveType, request.Status, RecordCount = count }, ip); }
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static EmployeeProfileResponse MapProfile(User u, EmployeeProfile? p) => new() { UserId = u.UserId, FullName = u.FullName, OfficialEmail = u.Email, PhoneNumber = p?.PhoneNumber, Address = p?.Address, DateOfBirth = p?.DateOfBirth, EmergencyContactName = p?.EmergencyContactName, EmergencyContactPhone = p?.EmergencyContactPhone, ProfilePictureUrl = string.IsNullOrWhiteSpace(p?.ProfilePicturePath) ? null : "/api/v2/employee-self-service/profile-picture" };
    private static EmployeeProfileSettingsResponse MapSettings(EmployeeProfileSetting s) => new() { Language = s.Language, TimeZone = s.TimeZone, DateFormat = s.DateFormat, Theme = s.Theme };
    private static System.Linq.Expressions.Expression<Func<LeaveRequest, DashboardLeaveItem>> MapLeaveExpression() => x => new DashboardLeaveItem { LeaveId = x.LeaveId, LeaveType = x.LeaveType, FromDate = x.FromDate, ToDate = x.ToDate, TotalDays = x.TotalDays, Status = x.Status, AppliedDate = x.CreatedDate };

    private static byte[] BuildCsv(List<SelfServiceLeaveHistoryItem> rows)
    {
        var sb = new StringBuilder(); sb.AppendLine("LeaveId,LeaveType,FromDate,ToDate,TotalDays,Status,AppliedDate,Reason,ManagerRemarks");
        foreach (var x in rows) sb.AppendLine(string.Join(',', x.LeaveId, Csv(x.LeaveType), x.FromDate.ToString("yyyy-MM-dd"), x.ToDate.ToString("yyyy-MM-dd"), x.TotalDays, Csv(x.Status), x.AppliedDate.ToString("yyyy-MM-dd HH:mm:ss"), Csv(x.Reason), Csv(x.ManagerRemarks ?? "")));
        return new UTF8Encoding(true).GetBytes(sb.ToString());
    }
    private static string Csv(string value) => value.Contains(',') || value.Contains('"') || value.Contains('\n') ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    private static byte[] BuildXlsx(List<SelfServiceLeaveHistoryItem> rows)
    {
        var headers = new[] { "LeaveId", "LeaveType", "FromDate", "ToDate", "TotalDays", "Status", "AppliedDate", "Reason", "ManagerRemarks" };
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            Add(zip, "[Content_Types].xml", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/></Types>");
            Add(zip, "_rels/.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
            Add(zip, "xl/_rels/workbook.xml.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/></Relationships>");
            Add(zip, "xl/workbook.xml", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"Leave History\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
            var sb = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?><worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData><row r=\"1\">");
            for (var c=0;c<headers.Length;c++) sb.Append(Cell(c+1,1,headers[c])); sb.Append("</row>");
            for (var r=0;r<rows.Count;r++) { var x=rows[r]; var vals=new[]{x.LeaveId.ToString(),x.LeaveType,x.FromDate.ToString("yyyy-MM-dd"),x.ToDate.ToString("yyyy-MM-dd"),x.TotalDays.ToString(),x.Status,x.AppliedDate.ToString("yyyy-MM-dd HH:mm:ss"),x.Reason,x.ManagerRemarks??""}; sb.Append($"<row r=\"{r+2}\">"); for(var c=0;c<vals.Length;c++) sb.Append(Cell(c+1,r+2,vals[c])); sb.Append("</row>"); }
            sb.Append("</sheetData></worksheet>"); Add(zip, "xl/worksheets/sheet1.xml", sb.ToString());
        }
        return stream.ToArray();
    }
    private static string Cell(int c,int r,string v)=>$"<c r=\"{Col(c)}{r}\" t=\"inlineStr\"><is><t>{SecurityElement.Escape(v)}</t></is></c>";
    private static string Col(int n){var s="";while(n>0){n--;s=(char)('A'+n%26)+s;n/=26;}return s;}
    private static void Add(ZipArchive z,string path,string text){var e=z.CreateEntry(path);using var w=new StreamWriter(e.Open(),new UTF8Encoding(false));w.Write(text);}
}
