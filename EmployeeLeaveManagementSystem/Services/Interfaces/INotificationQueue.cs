using EmployeeLeaveManagementSystem.DTOs;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface INotificationQueue
{
    ValueTask QueueAsync(NotificationDispatchMessage message, CancellationToken cancellationToken = default);

    ValueTask<NotificationDispatchMessage> DequeueAsync(CancellationToken cancellationToken);
}
