using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Implementations;
using EmployeeLeaveManagementSystem.Tests.TestHelpers;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;

namespace EmployeeLeaveManagementSystem.Tests.UnitTests;

public class LeavePolicyEngineServiceTests
{
    [Fact]
    public async Task ValidateLeaveRequest_ShouldExcludeWeekendsAndHolidays()
    {
        await using var context = TestDbContextFactory.Create();

        var holidayDate = GetFutureMonday();
        var workingDate = holidayDate.AddDays(1);

        context.HolidayCalendars.Add(new HolidayCalendar
        {
            HolidayName = "Test Holiday",
            HolidayDate = holidayDate,
            ScopeType = "Global",
            IsActive = true
        });

        await context.SaveChangesAsync();

        using var cache = new MemoryCache(
            new MemoryCacheOptions());

        var service = new LeavePolicyEngineService(
            context,
            new Mock<ILogger<LeavePolicyEngineService>>().Object,
            cache);

        var result = await service.ValidateLeaveRequestAsync(
            3,
            "CL",
            holidayDate,
            workingDate);

        Assert.True(
            result.IsValid,
            $"Validation failed: {result.Message}");

        Assert.Equal(1m, result.TotalWorkingDays);
    }

    private static DateTime GetFutureMonday()
    {
        var date = DateTime.Today.AddDays(15);

        while (date.DayOfWeek != DayOfWeek.Monday)
        {
            date = date.AddDays(1);
        }

        return date.Date;
    }

    [Fact]
    public async Task ValidateLeaveRequest_ShouldReject_WhenConsecutiveLimitExceeded()
    {
        var context = TestDbContextFactory.Create();

        var service = new LeavePolicyEngineService(
            context,
            new Mock<ILogger<LeavePolicyEngineService>>().Object,
            new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()));

        var fromDate = GetNextWorkingDay(10);
        var toDate = fromDate.AddDays(10);

        var result = await service.ValidateLeaveRequestAsync(
            3,
            "CL",
            fromDate,
            toDate);

        Assert.False(result.IsValid);
        Assert.Contains("maximum consecutive", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetActivePolicy_ShouldUseDepartmentOverrideWithFallback()
    {
        var context = TestDbContextFactory.Create();

        context.LeavePolicyConfigurations.Add(new LeavePolicyConfiguration
        {
            LeavePolicyConfigurationId = 2,
            PolicyName = "IT Override",
            ScopeType = "Department",
            DepartmentId = 1,
            IsActive = true,
            CreatedDate = DateTime.UtcNow,
            Rules = new List<LeavePolicyRule>
            {
                new LeavePolicyRule
                {
                    LeavePolicyRuleId = 4,
                    LeaveType = "CL",
                    LeaveTypeName = "Casual Leave",
                    MaxLeaveDaysPerYear = null,
                    MaxConsecutiveDaysPerRequest = 2,
                    MinimumNoticeDays = null,
                    CarryForwardAllowed = null,
                    CarryForwardCapDays = null,
                    IsActive = true
                }
            }
        });

        await context.SaveChangesAsync();

        var service = new LeavePolicyEngineService(
            context,
            new Mock<ILogger<LeavePolicyEngineService>>().Object,
            new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()));

        var policy = await service.GetActivePolicyAsync(1, "CL");

        Assert.Equal(2, policy.MaxConsecutiveDaysPerRequest);
        Assert.Equal(12, policy.MaxLeaveDaysPerYear);
        Assert.Equal(1, policy.MinimumNoticeDays);
        Assert.False(policy.CarryForwardAllowed);
        Assert.Equal(0, policy.CarryForwardCapDays);
    }

    [Fact]
    public async Task ValidateLeaveRequest_ShouldReject_WhenAnnualQuotaExceeded()
    {
        var context = TestDbContextFactory.Create();

        context.LeaveRequests.Add(new LeaveRequest
        {
            UserId = 3,
            LeaveType = "CL",
            FromDate = new DateTime(DateTime.Today.Year, 2, 2),
            ToDate = new DateTime(DateTime.Today.Year, 2, 13),
            TotalDays = 12,
            Reason = "Existing Leave",
            Status = "Approved",
            CreatedDate = DateTime.UtcNow,
            ApprovedDate = DateTime.UtcNow
        });

        await context.SaveChangesAsync();

        var service = new LeavePolicyEngineService(
            context,
            new Mock<ILogger<LeavePolicyEngineService>>().Object,
            new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()));

        var fromDate = GetNextWorkingDay(15);

        var result = await service.ValidateLeaveRequestAsync(
            3,
            "CL",
            fromDate,
            fromDate);

        Assert.False(result.IsValid);
        Assert.Contains("annual", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static DateTime GetNextWorkingDay(int daysFromToday)
    {
        var date = DateTime.Today.AddDays(daysFromToday);

        while (date.DayOfWeek == DayOfWeek.Saturday ||
               date.DayOfWeek == DayOfWeek.Sunday)
        {
            date = date.AddDays(1);
        }

        return date;
    }
}