using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Services.Implementations;
using EmployeeLeaveManagementSystem.Tests.TestHelpers;

namespace EmployeeLeaveManagementSystem.Tests.UnitTests;

public class NotificationPreferenceServiceTests
{
    [Fact]
    public async Task GetMyPreferences_ShouldCreateDefaultPreferences_WhenMissing()
    {
        var context = TestDbContextFactory.Create();
        var service = new NotificationPreferenceService(context);

        var result = await service.GetMyPreferencesAsync(3);

        Assert.True(result.EmailNotificationsEnabled);
        Assert.True(result.RealTimeNotificationsEnabled);
        Assert.Equal(3, result.UserId);
    }

    [Fact]
    public async Task UpdateMyPreferences_ShouldSaveUserPreferences()
    {
        var context = TestDbContextFactory.Create();
        var service = new NotificationPreferenceService(context);

        var result = await service.UpdateMyPreferencesAsync(3, new UpdateNotificationPreferenceRequest
        {
            EmailNotificationsEnabled = false,
            RealTimeNotificationsEnabled = true
        });

        Assert.False(result.EmailNotificationsEnabled);
        Assert.True(result.RealTimeNotificationsEnabled);
    }
}
