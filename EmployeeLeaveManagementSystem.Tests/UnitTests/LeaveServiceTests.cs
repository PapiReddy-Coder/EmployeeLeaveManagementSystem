using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Services.Implementations;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using EmployeeLeaveManagementSystem.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace EmployeeLeaveManagementSystem.Tests.UnitTests;

public class LeaveServiceTests
{
    [Fact]
    public async Task ApplyLeave_ShouldSubmitLeave_WhenBalanceIsSufficient()
    {
        var context = TestDbContextFactory.Create();

        var notificationMock = new Mock<INotificationService>();
        notificationMock
            .Setup(x => x.SendNotificationAsync(It.IsAny<int>(), It.IsAny<SendNotificationRequest>()))
            .ReturnsAsync(new NotificationResponse());

        var loggerMock = new Mock<ILogger<LeaveService>>();

        var service = new LeaveService(
            context,
            notificationMock.Object,
            loggerMock.Object);

        var request = new ApplyLeaveRequest
        {
            LeaveType = "CL",
            FromDate = GetNextWorkingDay(2),
            ToDate = GetNextWorkingDay(3),
            Reason = "Personal work"
        };

        var result = await service.ApplyLeaveAsync(3, request);

        Assert.NotNull(result);
        Assert.Equal("Pending", result.Status);
        Assert.True(result.TotalDays > 0);
    }

    [Fact]
    public async Task ApplyLeave_ShouldFail_WhenBalanceIsInsufficient()
    {
        var context = TestDbContextFactory.Create();

        var notificationMock = new Mock<INotificationService>();
        var loggerMock = new Mock<ILogger<LeaveService>>();

        var service = new LeaveService(
            context,
            notificationMock.Object,
            loggerMock.Object);

        var request = new ApplyLeaveRequest
        {
            LeaveType = "CL",
            FromDate = DateTime.Today.AddDays(2),
            ToDate = DateTime.Today.AddDays(30),
            Reason = "Long leave"
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ApplyLeaveAsync(3, request));
    }

    [Fact]
    public async Task ApproveLeave_ShouldDeductBalance_WhenApproved()
    {
        var context = TestDbContextFactory.Create();

        var notificationMock = new Mock<INotificationService>();
        notificationMock
            .Setup(x => x.SendNotificationAsync(It.IsAny<int>(), It.IsAny<SendNotificationRequest>()))
            .ReturnsAsync(new NotificationResponse());

        var loggerMock = new Mock<ILogger<LeaveService>>();

        var service = new LeaveService(
            context,
            notificationMock.Object,
            loggerMock.Object);

        var applyRequest = new ApplyLeaveRequest
        {
            LeaveType = "CL",
            FromDate = GetNextWorkingDay(2),
            ToDate = GetNextWorkingDay(2),
            Reason = "Personal work"
        };

        var leave = await service.ApplyLeaveAsync(3, applyRequest);

        var approveRequest = new LeaveDecisionRequest
        {
            ManagerRemarks = "Approved"
        };

        var approvedLeave = await service.ApproveLeaveAsync(
            leave.LeaveId,
            2,
            "Manager",
            approveRequest);

        var balance = context.LeaveBalances
            .First(x => x.UserId == 3 && x.LeaveType == "CL");

        Assert.Equal("Approved", approvedLeave.Status);
        Assert.True(balance.Used > 0);
        Assert.True(balance.AvailableBalance < 12);
    }

    [Fact]
    public async Task ApplyLeave_ShouldFail_WhenDatesOverlap()
    {
        var context = TestDbContextFactory.Create();

        var notificationMock = new Mock<INotificationService>();
        notificationMock
            .Setup(x => x.SendNotificationAsync(It.IsAny<int>(), It.IsAny<SendNotificationRequest>()))
            .ReturnsAsync(new NotificationResponse());

        var loggerMock = new Mock<ILogger<LeaveService>>();

        var service = new LeaveService(
            context,
            notificationMock.Object,
            loggerMock.Object);

        var request = new ApplyLeaveRequest
        {
            LeaveType = "CL",
            FromDate = GetNextWorkingDay(2),
            ToDate = GetNextWorkingDay(3),
            Reason = "First leave"
        };

        await service.ApplyLeaveAsync(3, request);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ApplyLeaveAsync(3, request));
    }
    private static DateTime GetNextWorkingDay(int minimumDaysFromToday = 2)
    {
        var date = DateTime.Today.AddDays(minimumDaysFromToday);

        while (date.DayOfWeek == DayOfWeek.Saturday ||
               date.DayOfWeek == DayOfWeek.Sunday)
        {
            date = date.AddDays(1);
        }

        return date;
    }
}