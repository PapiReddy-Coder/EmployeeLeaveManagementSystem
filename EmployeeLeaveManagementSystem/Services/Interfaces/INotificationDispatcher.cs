using EmployeeLeaveManagementSystem.DTOs;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface INotificationDispatcher
{
    Task DispatchAsync(NotificationDispatchMessage message, CancellationToken cancellationToken = default);
}
