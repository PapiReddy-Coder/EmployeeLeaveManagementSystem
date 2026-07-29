using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Implementations;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using EmployeeLeaveManagementSystem.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace EmployeeLeaveManagementSystem.Tests.UnitTests;

public class NotificationDispatcherTests
{
    [Fact]
    public async Task DispatchAsync_ShouldRespectDisabledPreferences()
    {
        var context = TestDbContextFactory.Create();
        context.NotificationPreferences.Add(new NotificationPreference
        {
            UserId = 3,
            EmailNotificationsEnabled = false,
            RealTimeNotificationsEnabled = false,
            CreatedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var emailMock = new Mock<IEmailService>();
        var realtimeMock = new Mock<IRealtimeNotificationService>();
        var loggerMock = new Mock<ILogger<NotificationDispatcher>>();

        var dispatcher = new NotificationDispatcher(
            context,
            emailMock.Object,
            realtimeMock.Object,
            loggerMock.Object);

        await dispatcher.DispatchAsync(new NotificationDispatchMessage
        {
            UserId = 3,
            Title = "Test",
            Message = "Test message"
        });

        emailMock.Verify(x => x.SendEmailAsync(It.IsAny<EmailMessageDto>(), It.IsAny<CancellationToken>()), Times.Never);
        realtimeMock.Verify(x => x.SendToUserAsync(It.IsAny<int>(), It.IsAny<NotificationDispatchMessage>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DispatchAsync_ShouldSendEmailAndRealtime_WhenPreferencesAreEnabled()
    {
        var context = TestDbContextFactory.Create();

        var emailMock = new Mock<IEmailService>();
        var realtimeMock = new Mock<IRealtimeNotificationService>();
        var loggerMock = new Mock<ILogger<NotificationDispatcher>>();

        var dispatcher = new NotificationDispatcher(
            context,
            emailMock.Object,
            realtimeMock.Object,
            loggerMock.Object);

        await dispatcher.DispatchAsync(new NotificationDispatchMessage
        {
            UserId = 3,
            Title = "Leave Approved",
            Message = "Your leave was approved."
        });

        emailMock.Verify(x => x.SendEmailAsync(It.IsAny<EmailMessageDto>(), It.IsAny<CancellationToken>()), Times.Once);
        realtimeMock.Verify(x => x.SendToUserAsync(3, It.IsAny<NotificationDispatchMessage>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
