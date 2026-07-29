using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Data;
using Microsoft.EntityFrameworkCore;
using EmployeeLeaveManagementSystem.Services.Interfaces;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class ScheduledReportService : IScheduledReportService
{
    private readonly IReportService _reportService;
    private readonly ILogger<ScheduledReportService> _logger;
    private readonly ApplicationDbContext _context;
    private readonly INotificationService _notificationService;

    public ScheduledReportService(IReportService reportService, ApplicationDbContext context,
        INotificationService notificationService, ILogger<ScheduledReportService> logger)
    {
        _reportService = reportService;
        _context = context;
        _notificationService = notificationService;
        _logger = logger;
    }

    public Task GenerateDailyReportsAsync(CancellationToken cancellationToken = default) => GenerateAsync(
        new[] { "LeaveApprovalPerformance" }, DateTime.UtcNow.Date.AddDays(-1), DateTime.UtcNow.Date.AddDays(-1), "Daily", cancellationToken);

    public Task GenerateWeeklyReportsAsync(CancellationToken cancellationToken = default) => GenerateAsync(
        new[] { "LeaveUtilization", "LeaveApprovalPerformance" }, DateTime.UtcNow.Date.AddDays(-7), DateTime.UtcNow.Date.AddDays(-1), "Weekly", cancellationToken);

    public Task GenerateMonthlyReportsAsync(CancellationToken cancellationToken = default)
    {
        var firstCurrent = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        return GenerateAsync(new[] { "EmployeeLeaveBalance", "DepartmentPerformance", "MonthlyAttendanceSummary" },
            firstCurrent.AddMonths(-1), firstCurrent.AddDays(-1), "Monthly", cancellationToken);
    }

    private async Task GenerateAsync(IEnumerable<string> reportTypes, DateTime from, DateTime to, string mode, CancellationToken cancellationToken)
    {
        foreach (var type in reportTypes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var generated = await _reportService.GenerateAsync(new GenerateReportRequest
                {
                    ReportType = type, Format = "xlsx", FromDate = from, ToDate = to
                }, null, "System Scheduler", mode);

                var adminIds = await _context.Users.AsNoTracking()
                    .Where(x => x.IsActive && x.Role == "Admin")
                    .Select(x => x.UserId)
                    .ToListAsync(cancellationToken);
                foreach (var adminId in adminIds)
                {
                    await _notificationService.SendNotificationAsync(0, new SendNotificationRequest
                    {
                        UserId = adminId,
                        Title = $"{mode} report generated",
                        Message = $"{generated.ReportType} report is ready. Report ID: {generated.GeneratedReportId}."
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Scheduled {Mode} report failed for {ReportType}", mode, type);
            }
        }
    }
}
