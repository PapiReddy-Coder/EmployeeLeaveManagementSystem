using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class NotificationPreferenceService : INotificationPreferenceService
{
    private readonly ApplicationDbContext _context;

    public NotificationPreferenceService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<NotificationPreferenceResponse> GetMyPreferencesAsync(int userId)
    {
        var preference = await EnsurePreferenceAsync(userId);
        return Map(preference);
    }

    public async Task<NotificationPreferenceResponse> UpdateMyPreferencesAsync(int userId, UpdateNotificationPreferenceRequest request)
    {
        var preference = await EnsurePreferenceAsync(userId);
        preference.EmailNotificationsEnabled = request.EmailNotificationsEnabled;
        preference.RealTimeNotificationsEnabled = request.RealTimeNotificationsEnabled;
        preference.UpdatedDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return Map(preference);
    }

    private async Task<NotificationPreference> EnsurePreferenceAsync(int userId)
    {
        var user = await _context.Users.FirstOrDefaultAsync(x => x.UserId == userId && x.IsActive)
            ?? throw new KeyNotFoundException("Active user not found.");

        var preference = await _context.NotificationPreferences
            .Include(x => x.User)
            .FirstOrDefaultAsync(x => x.UserId == userId);

        if (preference != null)
        {
            return preference;
        }

        preference = new NotificationPreference
        {
            UserId = userId,
            User = user,
            EmailNotificationsEnabled = true,
            RealTimeNotificationsEnabled = true,
            CreatedDate = DateTime.UtcNow
        };

        _context.NotificationPreferences.Add(preference);
        await _context.SaveChangesAsync();

        return preference;
    }

    private static NotificationPreferenceResponse Map(NotificationPreference preference)
    {
        return new NotificationPreferenceResponse
        {
            UserId = preference.UserId,
            UserName = preference.User.FullName,
            EmailNotificationsEnabled = preference.EmailNotificationsEnabled,
            RealTimeNotificationsEnabled = preference.RealTimeNotificationsEnabled,
            UpdatedDate = preference.UpdatedDate.HasValue
                ? preference.UpdatedDate.Value.ToLocalTime().ToString("dd-MM-yyyy hh:mm tt")
                : null
        };
    }
}
