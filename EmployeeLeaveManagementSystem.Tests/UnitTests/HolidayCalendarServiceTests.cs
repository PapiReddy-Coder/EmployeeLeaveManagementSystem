using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Services.Implementations;
using EmployeeLeaveManagementSystem.Tests.TestHelpers;

namespace EmployeeLeaveManagementSystem.Tests.UnitTests;

public class HolidayCalendarServiceTests
{
    [Fact]
    public async Task AddHoliday_ShouldCreateGlobalHoliday()
    {
        var context = TestDbContextFactory.Create();
        var service = new HolidayCalendarService(context, new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()));

        var result = await service.AddHolidayAsync(new CreateHolidayRequest
        {
            HolidayName = "Independence Day",
            HolidayDate = new DateTime(2026, 8, 15),
            ScopeType = "Global"
        });

        Assert.True(result.HolidayCalendarId > 0);
        Assert.Equal("Global", result.ScopeType);
    }

    [Fact]
    public async Task AddHoliday_ShouldRejectDepartmentScopeWithoutDepartmentId()
    {
        var context = TestDbContextFactory.Create();
        var service = new HolidayCalendarService(context, new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.AddHolidayAsync(new CreateHolidayRequest
        {
            HolidayName = "Department Holiday",
            HolidayDate = new DateTime(2026, 9, 1),
            ScopeType = "Department"
        }));
    }
}
