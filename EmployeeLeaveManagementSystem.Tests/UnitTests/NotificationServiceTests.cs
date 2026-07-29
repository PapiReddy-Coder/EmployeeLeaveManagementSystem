using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Services.Implementations;
using EmployeeLeaveManagementSystem.Tests.TestHelpers;
using Microsoft.Extensions.Caching.Memory;

namespace EmployeeLeaveManagementSystem.Tests.UnitTests;

public class NotificationServiceTests
{
    [Fact]
    public async Task SendNotification_ShouldCreateNotification_WhenUserIsActive()
    {
        var context = TestDbContextFactory.Create();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var service = new NotificationService(context, cache);

        var request = new SendNotificationRequest
        {
            UserId = 3,
            Title = "Test Notification",
            Message = "This is a test notification"
        };

        var result = await service.SendNotificationAsync(1, request);

        Assert.NotNull(result);
        Assert.Equal("Test Notification", result.Title);
        Assert.Equal(3, result.UserId);
        Assert.False(result.IsRead);
    }

    [Fact]
    public async Task SendNotification_ShouldThrow_WhenTargetUserIsInactive()
    {
        var context = TestDbContextFactory.Create();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var user = context.Users.First(x => x.UserId == 3);
        user.IsActive = false;
        await context.SaveChangesAsync();

        var service = new NotificationService(context, cache);

        var request = new SendNotificationRequest
        {
            UserId = 3,
            Title = "Invalid Notification",
            Message = "Should fail"
        };

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.SendNotificationAsync(1, request));
    }

    [Fact]
    public async Task GetMyNotifications_ShouldReturnUserNotifications()
    {
        var context = TestDbContextFactory.Create();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var service = new NotificationService(context, cache);

        await service.SendNotificationAsync(1, new SendNotificationRequest
        {
            UserId = 3,
            Title = "Leave Approved",
            Message = "Your leave has been approved"
        });

        var result = await service.GetMyNotificationsAsync(3);

        Assert.NotNull(result);
        Assert.Single(result);
        Assert.Equal("Leave Approved", result[0].Title);
    }

    [Fact]
    public async Task MarkAsRead_ShouldUpdateNotificationStatus()
    {
        var context = TestDbContextFactory.Create();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var service = new NotificationService(context, cache);

        var notification = await service.SendNotificationAsync(1, new SendNotificationRequest
        {
            UserId = 3,
            Title = "Read Test",
            Message = "Testing read status"
        });

        var result = await service.MarkAsReadAsync(3, notification.NotificationId);

        Assert.True(result.IsRead);
        Assert.NotNull(result.ReadDate);
    }

    [Fact]
    public async Task MarkAsRead_ShouldThrow_WhenNotificationDoesNotBelongToUser()
    {
        var context = TestDbContextFactory.Create();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var service = new NotificationService(context, cache);

        var notification = await service.SendNotificationAsync(1, new SendNotificationRequest
        {
            UserId = 3,
            Title = "Ownership Test",
            Message = "Testing notification ownership"
        });

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.MarkAsReadAsync(2, notification.NotificationId));
    }
}