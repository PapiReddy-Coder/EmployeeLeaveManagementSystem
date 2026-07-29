using System.IO.Compression;
using System.Security;
using System.Text;
using System.Text.Json;
using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class ReportService : IReportService
{
    private static readonly HashSet<string> SupportedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "LeaveUtilization", "EmployeeLeaveBalance", "DepartmentPerformance",
        "MonthlyAttendanceSummary", "LeaveApprovalPerformance"
    };

    private readonly ApplicationDbContext _context;
    private readonly IAuditService _auditService;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<ReportService> _logger;

    public ReportService(ApplicationDbContext context, IAuditService auditService, IConfiguration configuration,
        IWebHostEnvironment environment, ILogger<ReportService> logger)
    {
        _context = context;
        _auditService = auditService;
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
    }

    public async Task<GeneratedReportResponse> GenerateAsync(GenerateReportRequest request, int? generatedBy,
        string? generatedByName, string generationMode = "Manual")
    {
        Validate(request);
        var format = request.Format.ToLowerInvariant();
        var now = DateTime.UtcNow;
        var report = new GeneratedReport
        {
            ReportName = $"{request.ReportType}_{request.FromDate:yyyy-MM-dd}_{request.ToDate:yyyy-MM-dd}_{now:yyyyMMdd_HHmmss}",
            ReportType = request.ReportType,
            GeneratedBy = generatedBy,
            GeneratedByName = generatedByName,
            GeneratedAt = now,
            PeriodFrom = request.FromDate.Date,
            PeriodTo = request.ToDate.Date,
            FileFormat = format,
            Status = "Processing",
            GenerationMode = generationMode,
            FilterJson = JsonSerializer.Serialize(request)
        };

        _context.GeneratedReports.Add(report);
        await _context.SaveChangesAsync();

        try
        {
            var rows = await BuildRowsAsync(request);
            var bytes = format == "csv" ? BuildCsv(rows) : BuildXlsx(rows, request.ReportType);
            var root = ResolveStorageRoot();
            Directory.CreateDirectory(root);
            var fileName = $"{report.ReportName}.{format}";
            var path = Path.Combine(root, fileName);
            await File.WriteAllBytesAsync(path, bytes);

            report.FilePath = path;
            report.FileSizeBytes = bytes.LongLength;
            report.Status = "Success";
            report.FailureReason = null;
            await _context.SaveChangesAsync();

            await _auditService.LogAsync(new AuditCreateRequest
            {
                UserId = generatedBy,
                UserName = generatedByName,
                ModuleName = "Reporting",
                ActionName = "Generated",
                EntityName = nameof(GeneratedReport),
                EntityId = report.GeneratedReportId.ToString(),
                UpdatedValues = new { report.ReportType, report.FileFormat, report.PeriodFrom, report.PeriodTo, report.GenerationMode }
            });

            _logger.LogInformation("Report generated. Id {ReportId}, Type {ReportType}, Mode {Mode}", report.GeneratedReportId, report.ReportType, generationMode);
            return Map(report);
        }
        catch (Exception ex)
        {
            report.Status = "Failed";
            report.FailureReason = ex.Message.Length > 1900 ? ex.Message[..1900] : ex.Message;
            await _context.SaveChangesAsync();
            _logger.LogError(ex, "Report generation failed. Id {ReportId}, Type {ReportType}", report.GeneratedReportId, report.ReportType);
            throw;
        }
    }

    public async Task<GeneratedReportResponse> RegenerateAsync(long reportId, int generatedBy, string generatedByName)
    {
        var existing = await _context.GeneratedReports.AsNoTracking().FirstOrDefaultAsync(x => x.GeneratedReportId == reportId && !x.IsDeleted)
            ?? throw new KeyNotFoundException("Generated report not found.");
        var filter = string.IsNullOrWhiteSpace(existing.FilterJson)
            ? new GenerateReportRequest { ReportType = existing.ReportType, Format = existing.FileFormat, FromDate = existing.PeriodFrom, ToDate = existing.PeriodTo }
            : JsonSerializer.Deserialize<GenerateReportRequest>(existing.FilterJson!)
              ?? throw new InvalidOperationException("Stored report filter is invalid.");
        return await GenerateAsync(filter, generatedBy, generatedByName, "Regeneration");
    }

    public async Task<PagedReportHistoryResponse> GetHistoryAsync(int pageNumber, int pageSize, string? reportType, string? status)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = _context.GeneratedReports.AsNoTracking().Where(x => !x.IsDeleted);
        if (!string.IsNullOrWhiteSpace(reportType)) query = query.Where(x => x.ReportType == reportType);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        var total = await query.CountAsync();
        var items = await query.OrderByDescending(x => x.GeneratedAt).Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedReportHistoryResponse { PageNumber = pageNumber, PageSize = pageSize, TotalCount = total, Items = items.Select(Map).ToList() };
    }

    public async Task<GeneratedReportResponse> GetByIdAsync(long reportId)
    {
        var report = await _context.GeneratedReports.AsNoTracking().FirstOrDefaultAsync(x => x.GeneratedReportId == reportId && !x.IsDeleted)
            ?? throw new KeyNotFoundException("Generated report not found.");
        return Map(report);
    }

    public async Task<ReportDownloadResult> DownloadAsync(long reportId)
    {
        var report = await _context.GeneratedReports.AsNoTracking().FirstOrDefaultAsync(x => x.GeneratedReportId == reportId && !x.IsDeleted)
            ?? throw new KeyNotFoundException("Generated report not found.");
        if (report.Status != "Success" || string.IsNullOrWhiteSpace(report.FilePath) || !File.Exists(report.FilePath))
            throw new FileNotFoundException("Generated report file is unavailable.");
        return new ReportDownloadResult
        {
            Content = await File.ReadAllBytesAsync(report.FilePath),
            ContentType = report.FileFormat == "xlsx" ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" : "text/csv",
            FileName = Path.GetFileName(report.FilePath)
        };
    }

    public async Task DeleteAsync(long reportId, int deletedBy)
    {
        var report = await _context.GeneratedReports.FirstOrDefaultAsync(x => x.GeneratedReportId == reportId && !x.IsDeleted)
            ?? throw new KeyNotFoundException("Generated report not found.");
        if (!string.IsNullOrWhiteSpace(report.FilePath) && File.Exists(report.FilePath)) File.Delete(report.FilePath);
        report.IsDeleted = true;
        report.DeletedBy = deletedBy;
        report.DeletedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        await _auditService.LogAsync(new AuditCreateRequest
        {
            UserId = deletedBy, ModuleName = "Reporting", ActionName = "Deleted",
            EntityName = nameof(GeneratedReport), EntityId = reportId.ToString(),
            PreviousValues = new { report.ReportName, report.FilePath, report.Status }
        });
    }

    public async Task<int> DeleteExpiredAsync(int retentionDays, int deletedBy = 0)
    {
        var threshold = DateTime.UtcNow.AddDays(-Math.Max(1, retentionDays));
        var reports = await _context.GeneratedReports.Where(x => !x.IsDeleted && x.GeneratedAt < threshold).ToListAsync();
        foreach (var report in reports)
        {
            if (!string.IsNullOrWhiteSpace(report.FilePath) && File.Exists(report.FilePath)) File.Delete(report.FilePath);
            report.IsDeleted = true; report.DeletedBy = deletedBy; report.DeletedAt = DateTime.UtcNow;
        }
        await _context.SaveChangesAsync();
        return reports.Count;
    }

    private void Validate(GenerateReportRequest request)
    {
        if (!SupportedTypes.Contains(request.ReportType))
            throw new ArgumentException($"Unsupported report type. Supported values: {string.Join(", ", SupportedTypes)}.");
        if (request.FromDate.Date > request.ToDate.Date) throw new ArgumentException("From date must be on or before to date.");
        if (!string.Equals(request.Format, "csv", StringComparison.OrdinalIgnoreCase) && !string.Equals(request.Format, "xlsx", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Format must be csv or xlsx.");
    }

    private async Task<List<Dictionary<string, object?>>> BuildRowsAsync(GenerateReportRequest request)
    {
        return request.ReportType.ToLowerInvariant() switch
        {
            "leaveutilization" => await LeaveUtilizationAsync(request),
            "employeeleavebalance" => await EmployeeBalanceAsync(request),
            "departmentperformance" => await DepartmentPerformanceAsync(request),
            "monthlyattendancesummary" => await MonthlyAttendanceAsync(request),
            "leaveapprovalperformance" => await ApprovalPerformanceAsync(request),
            _ => throw new ArgumentException("Unsupported report type.")
        };
    }

    private IQueryable<LeaveRequest> FilterLeaves(ReportFilterRequest request)
    {
        var toExclusive = request.ToDate.Date.AddDays(1);
        IQueryable<LeaveRequest> query = _context.LeaveRequests.AsNoTracking().Include(x => x.User).ThenInclude(x => x.Department)
            .Where(x => x.CreatedDate >= request.FromDate.Date && x.CreatedDate < toExclusive);
        if (request.DepartmentId.HasValue) query = query.Where(x => x.User.DepartmentId == request.DepartmentId);
        if (request.EmployeeId.HasValue) query = query.Where(x => x.UserId == request.EmployeeId);
        if (!string.IsNullOrWhiteSpace(request.LeaveType)) query = query.Where(x => x.LeaveType == request.LeaveType);
        return query;
    }

    private async Task<List<Dictionary<string, object?>>> LeaveUtilizationAsync(ReportFilterRequest request)
    {
        var items = await FilterLeaves(request).Where(x => x.Status == "Approved").ToListAsync();
        return items.GroupBy(x => new { x.UserId, x.User.FullName, Department = x.User.Department != null ? x.User.Department.DepartmentName : "Unassigned", x.LeaveType })
            .Select(g => Row(("EmployeeId", g.Key.UserId), ("EmployeeName", g.Key.FullName), ("Department", g.Key.Department),
                ("LeaveType", g.Key.LeaveType), ("ApprovedRequests", g.Count()), ("ApprovedLeaveDays", g.Sum(x => x.TotalDays))))
            .OrderBy(x => x["EmployeeName"]).ToList();
    }

    private async Task<List<Dictionary<string, object?>>> EmployeeBalanceAsync(ReportFilterRequest request)
    {
        var query = _context.LeaveBalances.AsNoTracking().Include(x => x.User).ThenInclude(x => x.Department).AsQueryable();
        if (request.DepartmentId.HasValue) query = query.Where(x => x.User.DepartmentId == request.DepartmentId);
        if (request.EmployeeId.HasValue) query = query.Where(x => x.UserId == request.EmployeeId);
        if (!string.IsNullOrWhiteSpace(request.LeaveType)) query = query.Where(x => x.LeaveType == request.LeaveType);
        return (await query.ToListAsync()).Select(x => Row(("EmployeeId", x.UserId), ("EmployeeName", x.User.FullName),
            ("Department", x.User.Department?.DepartmentName ?? "Unassigned"), ("LeaveType", x.LeaveType),
            ("TotalCredited", x.TotalCredited), ("Used", x.Used), ("AvailableBalance", x.AvailableBalance))).ToList();
    }

    private async Task<List<Dictionary<string, object?>>> DepartmentPerformanceAsync(ReportFilterRequest request)
    {
        var leaves = await FilterLeaves(request).ToListAsync();
        var departments = await _context.Departments.AsNoTracking().Where(x => !request.DepartmentId.HasValue || x.DepartmentId == request.DepartmentId).ToListAsync();
        return departments.Select(d =>
        {
            var items = leaves.Where(x => x.User.DepartmentId == d.DepartmentId).ToList();
            var employeeCount = _context.Users.Count(x => x.IsActive && x.Role == "Employee" && x.DepartmentId == d.DepartmentId);
            return Row(("DepartmentId", d.DepartmentId), ("DepartmentName", d.DepartmentName), ("ActiveEmployees", employeeCount),
                ("TotalRequests", items.Count), ("Approved", items.Count(x => x.Status == "Approved")),
                ("Pending", items.Count(x => x.Status.StartsWith("Pending"))), ("Rejected", items.Count(x => x.Status == "Rejected")),
                ("ApprovedLeaveDays", items.Where(x => x.Status == "Approved").Sum(x => x.TotalDays)));
        }).ToList();
    }

    private async Task<List<Dictionary<string, object?>>> MonthlyAttendanceAsync(ReportFilterRequest request)
    {
        var users = _context.Users.AsNoTracking().Include(x => x.Department).Where(x => x.IsActive && x.Role == "Employee");
        if (request.DepartmentId.HasValue) users = users.Where(x => x.DepartmentId == request.DepartmentId);
        if (request.EmployeeId.HasValue) users = users.Where(x => x.UserId == request.EmployeeId);
        var userList = await users.ToListAsync();
        var leaves = await FilterLeaves(request).ToListAsync();
        var holidays = await _context.HolidayCalendars.AsNoTracking().Where(x => x.IsActive && x.HolidayDate >= request.FromDate.Date && x.HolidayDate <= request.ToDate.Date).ToListAsync();
        var rows = new List<Dictionary<string, object?>>();
        foreach (var user in userList)
        {
            var userLeaves = leaves.Where(x => x.UserId == user.UserId).ToList();
            var holidayDates = holidays.Where(x => x.ScopeType == "Global" || x.DepartmentId == user.DepartmentId).Select(x => x.HolidayDate.Date).Distinct().ToHashSet();
            var workingDays = Enumerable.Range(0, (request.ToDate.Date - request.FromDate.Date).Days + 1)
                .Select(i => request.FromDate.Date.AddDays(i))
                .Count(d => d.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday && !holidayDates.Contains(d));
            var approvedDays = userLeaves.Where(x => x.Status == "Approved").Sum(x => x.TotalDays);
            var balance = await _context.LeaveBalances.Where(x => x.UserId == user.UserId && (request.LeaveType == null || x.LeaveType == request.LeaveType)).SumAsync(x => (decimal?)x.AvailableBalance) ?? 0;
            rows.Add(Row(("EmployeeId", user.UserId), ("EmployeeName", user.FullName), ("Department", user.Department?.DepartmentName ?? "Unassigned"),
                ("TotalWorkingDays", workingDays), ("ApprovedLeaveDays", approvedDays),
                ("PendingLeaveRequests", userLeaves.Count(x => x.Status.StartsWith("Pending"))),
                ("RejectedLeaveRequests", userLeaves.Count(x => x.Status == "Rejected")),
                ("LeaveUtilizationPercentage", workingDays == 0 ? 0 : Math.Round(approvedDays / workingDays * 100, 2)),
                ("RemainingLeaveBalance", balance), ("HolidayCount", holidayDates.Count)));
        }
        return rows;
    }

    private async Task<List<Dictionary<string, object?>>> ApprovalPerformanceAsync(ReportFilterRequest request)
    {
        var toExclusive = request.ToDate.Date.AddDays(1);
        var query = _context.LeaveApprovalSteps.AsNoTracking().Include(x => x.ApproverUser).Include(x => x.LeaveRequest).ThenInclude(x => x.User)
            .Where(x => x.CreatedDate >= request.FromDate.Date && x.CreatedDate < toExclusive);
        if (request.DepartmentId.HasValue) query = query.Where(x => x.LeaveRequest.User.DepartmentId == request.DepartmentId);
        if (request.EmployeeId.HasValue) query = query.Where(x => x.LeaveRequest.UserId == request.EmployeeId);
        if (!string.IsNullOrWhiteSpace(request.LeaveType)) query = query.Where(x => x.LeaveRequest.LeaveType == request.LeaveType);
        var items = await query.ToListAsync();
        return items.GroupBy(x => new { x.ApproverUserId, x.ApproverUser.FullName })
            .Select(g =>
            {
                var completed = g.Where(x => x.ActionDate.HasValue).ToList();
                var avgHours = completed.Count == 0 ? 0 : completed.Average(x => (x.ActionDate!.Value - x.CreatedDate).TotalHours);
                return Row(("ApproverId", g.Key.ApproverUserId), ("ApproverName", g.Key.FullName),
                    ("Approved", g.Count(x => x.Status == "Approved")), ("Rejected", g.Count(x => x.Status == "Rejected")),
                    ("Pending", g.Count(x => x.Status == "Pending")), ("AverageApprovalHours", Math.Round(avgHours, 2)));
            }).ToList();
    }

    private static Dictionary<string, object?> Row(params (string Key, object? Value)[] cells) => cells.ToDictionary(x => x.Key, x => x.Value);

    private string ResolveStorageRoot()
    {
        var configured = _configuration["ReportingSettings:StoragePath"];
        if (string.IsNullOrWhiteSpace(configured)) return Path.Combine(_environment.ContentRootPath, "GeneratedReports");
        return Path.IsPathRooted(configured) ? configured : Path.Combine(_environment.ContentRootPath, configured);
    }

    private static byte[] BuildCsv(List<Dictionary<string, object?>> rows)
    {
        if (rows.Count == 0) return Encoding.UTF8.GetBytes("No data\r\n");
        var headers = rows[0].Keys.ToList();
        var builder = new StringBuilder();
        builder.AppendLine(string.Join(',', headers.Select(EscapeCsv)));
        foreach (var row in rows) builder.AppendLine(string.Join(',', headers.Select(h => EscapeCsv(FormatValue(row.GetValueOrDefault(h))))));
        return new UTF8Encoding(true).GetBytes(builder.ToString());
    }

    private static string EscapeCsv(object? value)
    {
        var text = value?.ToString() ?? string.Empty;
        return text.Contains(',') || text.Contains('"') || text.Contains('\n') ? $"\"{text.Replace("\"", "\"\"")}\"" : text;
    }

    private static string FormatValue(object? value) => value switch
    {
        null => string.Empty,
        DateTime date => date.ToString("yyyy-MM-dd HH:mm:ss"),
        decimal number => number.ToString("0.##"),
        double number => number.ToString("0.##"),
        _ => value.ToString() ?? string.Empty
    };

    private static byte[] BuildXlsx(List<Dictionary<string, object?>> rows, string sheetName)
    {
        var headers = rows.Count == 0 ? new List<string> { "Message" } : rows[0].Keys.ToList();
        if (rows.Count == 0) rows.Add(Row(("Message", "No data")));
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            AddEntry(archive, "[Content_Types].xml", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/></Types>");
            AddEntry(archive, "_rels/.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
            AddEntry(archive, "xl/_rels/workbook.xml.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/></Relationships>");
            AddEntry(archive, "xl/workbook.xml", $"<?xml version=\"1.0\" encoding=\"UTF-8\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"{Xml(sheetName[..Math.Min(sheetName.Length, 31)])}\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
            var sb = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?><worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>");
            sb.Append("<row r=\"1\">");
            for (var i = 0; i < headers.Count; i++) sb.Append(InlineCell(i + 1, 1, headers[i]));
            sb.Append("</row>");
            for (var r = 0; r < rows.Count; r++)
            {
                sb.Append($"<row r=\"{r + 2}\">");
                for (var c = 0; c < headers.Count; c++) sb.Append(InlineCell(c + 1, r + 2, FormatValue(rows[r].GetValueOrDefault(headers[c]))));
                sb.Append("</row>");
            }
            sb.Append("</sheetData></worksheet>");
            AddEntry(archive, "xl/worksheets/sheet1.xml", sb.ToString());
        }
        return stream.ToArray();
    }

    private static string InlineCell(int column, int row, string text) => $"<c r=\"{ColumnName(column)}{row}\" t=\"inlineStr\"><is><t>{Xml(text)}</t></is></c>";
    private static string ColumnName(int number) { var s = ""; while (number > 0) { number--; s = (char)('A' + number % 26) + s; number /= 26; } return s; }
    private static string Xml(string text) => SecurityElement.Escape(text) ?? string.Empty;
    private static void AddEntry(ZipArchive archive, string path, string text) { var entry = archive.CreateEntry(path); using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false)); writer.Write(text); }

    private static GeneratedReportResponse Map(GeneratedReport x) => new()
    {
        GeneratedReportId = x.GeneratedReportId, ReportName = x.ReportName, ReportType = x.ReportType,
        GeneratedBy = x.GeneratedBy, GeneratedByName = x.GeneratedByName,
        GeneratedAt = x.GeneratedAt.ToString("dd-MM-yyyy hh:mm tt"),
        ReportingPeriod = $"{x.PeriodFrom:dd-MM-yyyy} to {x.PeriodTo:dd-MM-yyyy}", FileFormat = x.FileFormat,
        Status = x.Status, GenerationMode = x.GenerationMode, FileSizeBytes = x.FileSizeBytes, FailureReason = x.FailureReason
    };
}
