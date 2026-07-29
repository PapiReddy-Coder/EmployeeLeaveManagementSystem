namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface IScheduledReportService
{
    Task GenerateDailyReportsAsync(CancellationToken cancellationToken = default);
    Task GenerateWeeklyReportsAsync(CancellationToken cancellationToken = default);
    Task GenerateMonthlyReportsAsync(CancellationToken cancellationToken = default);
}
