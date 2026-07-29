using EmployeeLeaveManagementSystem.DTOs;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface INotificationPreferenceService
{
    Task<NotificationPreferenceResponse> GetMyPreferencesAsync(int userId);

    Task<NotificationPreferenceResponse> UpdateMyPreferencesAsync(int userId, UpdateNotificationPreferenceRequest request);
}
