using EmployeeLeaveManagementSystem.Services.Interfaces;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class LeaveAccrualHostedService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;
    private readonly ILogger<LeaveAccrualHostedService> _logger;

    public LeaveAccrualHostedService(IServiceProvider serviceProvider, IConfiguration configuration, ILogger<LeaveAccrualHostedService> logger)
    {
        _serviceProvider = serviceProvider;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var configuredDay = _configuration.GetValue<int>("LeaveAccrualSettings:AccrualDayOfMonth", 1);
                if (DateTime.Today.Day == configuredDay)
                {
                    using var scope = _serviceProvider.CreateScope();
                    var accrualService = scope.ServiceProvider.GetRequiredService<ILeaveAccrualService>();
                    await accrualService.RunMonthlyAccrualAsync(stoppingToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while running leave accrual hosted service.");
            }

            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }
}
