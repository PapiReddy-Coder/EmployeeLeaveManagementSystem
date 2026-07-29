
using EmployeeLeaveManagementSystem.Services.Interfaces;

namespace EmployeeLeaveManagementSystem.BackgroundServices;

public class NotificationQueueHostedService : BackgroundService
{
    private readonly INotificationQueue _queue;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<NotificationQueueHostedService> _logger;
    private const int MaxRetryAttempts = 3;

    public NotificationQueueHostedService(
        INotificationQueue queue,
        IServiceProvider serviceProvider,
        ILogger<NotificationQueueHostedService> logger)
    {
        _queue = queue;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Notification queue hosted service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var message = await _queue.DequeueAsync(stoppingToken);

                using var scope = _serviceProvider.CreateScope();
                var dispatcher = scope.ServiceProvider.GetRequiredService<INotificationDispatcher>();

                try
                {
                    await dispatcher.DispatchAsync(message, stoppingToken);
                }
                catch (Exception ex) when (message.Attempt < MaxRetryAttempts)
                {
                    _logger.LogWarning(ex,
                        "Notification dispatch failed. Retrying. UserId {UserId}, Title {Title}, Attempt {Attempt}",
                        message.UserId, message.Title, message.Attempt);

                    message.Attempt++;
                    await Task.Delay(TimeSpan.FromSeconds(2 * message.Attempt), stoppingToken);
                    await _queue.QueueAsync(message, stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "Notification dispatch permanently failed after retries. UserId {UserId}, Title {Title}, Attempt {Attempt}",
                        message.UserId, message.Title, message.Attempt);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error in notification queue hosted service.");
            }
        }
    }
}
