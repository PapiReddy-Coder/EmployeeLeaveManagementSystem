using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Implementations;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EmployeeLeaveManagementSystem.Tests;

public class ReportingDashboardServiceTests
{
    [Fact]
    public async Task EmployeeDashboard_ReturnsOnlyEmployeeData()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new ApplicationDbContext(options);
        var employee = new User { UserId = 1, FullName = "Employee One", Email = "e1@test.com", PasswordHash = "x", Role = "Employee" };
        context.Users.Add(employee);
        context.LeaveBalances.Add(new LeaveBalance { UserId = 1, User = employee, LeaveType = "CL", TotalCredited = 12, Used = 2, AvailableBalance = 10 });
        context.Notifications.Add(new Notification { UserId = 1, User = employee, Title = "Test", Message = "Message", CreatedBy = 1 });
        await context.SaveChangesAsync();

        var service = new ReportingDashboardService(context, NullLogger<ReportingDashboardService>.Instance);
        var result = await service.GetEmployeeDashboardAsync(1);

        result.LeaveBalance.Should().ContainSingle();
        result.LeaveBalance[0].AvailableBalance.Should().Be(10);
        result.RecentNotifications.Should().ContainSingle();
    }

    [Fact]
    public async Task AdminDashboard_ReturnsOrganizationSummary()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new ApplicationDbContext(options);
        var employee = new User { UserId = 1, FullName = "Employee One", Email = "e1@test.com", PasswordHash = "x", Role = "Employee" };
        context.Users.Add(employee);
        context.LeaveRequests.Add(new LeaveRequest
        {
            UserId = 1, User = employee, LeaveType = "CL", FromDate = DateTime.UtcNow.Date,
            ToDate = DateTime.UtcNow.Date, TotalDays = 1, Reason = "Test", Status = "Approved", CreatedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var service = new ReportingDashboardService(context, NullLogger<ReportingDashboardService>.Instance);
        var result = await service.GetAdminDashboardAsync(DateTime.UtcNow.AddDays(-1), DateTime.UtcNow);

        result.OrganizationLeaveSummary.ActiveEmployees.Should().Be(1);
        result.OrganizationLeaveSummary.ApprovedRequests.Should().Be(1);
    }
}
