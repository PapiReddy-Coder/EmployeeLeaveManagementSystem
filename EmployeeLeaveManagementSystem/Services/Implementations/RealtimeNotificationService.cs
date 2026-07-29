using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Hubs;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class RealtimeNotificationService : IRealtimeNotificationService
{
    private readonly IHubContext<NotificationHub> _hubContext;

    public RealtimeNotificationService(IHubContext<NotificationHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task SendToUserAsync(int userId, NotificationDispatchMessage message, CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients
            .Group($"user-{userId}")
            .SendAsync("ReceiveNotification", new
            {
                userId,
                title = message.Title,
                message = message.Message,
                createdAt = DateTime.UtcNow
            }, cancellationToken);
    }
}
