using EmployeeLeaveManagementSystem.Services.Interfaces;

namespace EmployeeLeaveManagementSystem.BackgroundServices;

public class CarryForwardHostedService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<CarryForwardHostedService> _logger;

    public CarryForwardHostedService(IServiceProvider serviceProvider, ILogger<CarryForwardHostedService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Carry-forward hosted service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.UtcNow;
            if (now.Month == 1 && now.Day == 1 && now.Hour == 0)
            {
                using var scope = _serviceProvider.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<ICarryForwardService>();
                await service.ProcessCarryForwardAsync(now.Year - 1, now.Year, stoppingToken);
            }

            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }
}
