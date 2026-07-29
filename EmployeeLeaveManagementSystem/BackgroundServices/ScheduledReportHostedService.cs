using EmployeeLeaveManagementSystem.Services.Interfaces;

namespace EmployeeLeaveManagementSystem.BackgroundServices;

public class ScheduledReportHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ScheduledReportHostedService> _logger;
    private DateTime? _lastDaily;
    private DateTime? _lastWeekly;
    private DateTime? _lastMonthly;

    public ScheduledReportHostedService(IServiceScopeFactory scopeFactory, IConfiguration configuration, ILogger<ScheduledReportHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunDueReportsAsync(stoppingToken);
                await CleanupAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Scheduled report background cycle failed.");
            }
            await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
        }
    }

    private async Task RunDueReportsAsync(CancellationToken token)
    {
        var now = DateTime.Now;
        using var scope = _scopeFactory.CreateScope();
        var systemConfiguration = scope.ServiceProvider.GetRequiredService<ISystemConfigurationService>();
        var dailyHour = await systemConfiguration.GetValueAsync("reporting.dailyhour", _configuration.GetValue("ReportingSettings:DailyHour", 1), token);
        var weeklyHour = await systemConfiguration.GetValueAsync("reporting.weeklyhour", _configuration.GetValue("ReportingSettings:WeeklyHour", 2), token);
        var monthlyHour = await systemConfiguration.GetValueAsync("reporting.monthlyhour", _configuration.GetValue("ReportingSettings:MonthlyHour", 3), token);
        var features = scope.ServiceProvider.GetRequiredService<IFeatureToggleService>();
        if (!await features.IsEnabledAsync("scheduledreportgeneration", true, token))
        {
            _logger.LogInformation("Scheduled report generation is disabled by feature toggle.");
            return;
        }
        var scheduler = scope.ServiceProvider.GetRequiredService<IScheduledReportService>();

        if (now.Hour >= dailyHour && _lastDaily?.Date != now.Date)
        {
            await scheduler.GenerateDailyReportsAsync(token); _lastDaily = now;
        }
        if (now.DayOfWeek == DayOfWeek.Monday && now.Hour >= weeklyHour && _lastWeekly?.Date != now.Date)
        {
            await scheduler.GenerateWeeklyReportsAsync(token); _lastWeekly = now;
        }
        if (now.Day == 1 && now.Hour >= monthlyHour && _lastMonthly?.Date != now.Date)
        {
            await scheduler.GenerateMonthlyReportsAsync(token); _lastMonthly = now;
        }
    }

    private async Task CleanupAsync(CancellationToken token)
    {
        if (DateTime.Now.Hour != 4) return;
        using var scope = _scopeFactory.CreateScope();
        var reports = scope.ServiceProvider.GetRequiredService<IReportService>();
        var systemConfiguration = scope.ServiceProvider.GetRequiredService<ISystemConfigurationService>();
        var days = await systemConfiguration.GetValueAsync("reporting.retentiondays", _configuration.GetValue("ReportingSettings:RetentionDays", 90), token);
        await reports.DeleteExpiredAsync(days);
    }
}
