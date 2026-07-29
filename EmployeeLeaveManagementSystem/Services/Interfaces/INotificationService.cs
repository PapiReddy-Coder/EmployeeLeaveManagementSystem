using EmployeeLeaveManagementSystem.DTOs;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface INotificationService
{
    Task<NotificationResponse> SendNotificationAsync(int createdBy, SendNotificationRequest request);
    Task<List<NotificationResponse>> GetMyNotificationsAsync(int userId);
    Task<NotificationResponse> MarkAsReadAsync(int userId, int notificationId);
}
