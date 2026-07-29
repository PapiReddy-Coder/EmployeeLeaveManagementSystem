using EmployeeLeaveManagementSystem.DTOs;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface IRealtimeNotificationService
{
    Task SendToUserAsync(int userId, NotificationDispatchMessage message, CancellationToken cancellationToken = default);
}
