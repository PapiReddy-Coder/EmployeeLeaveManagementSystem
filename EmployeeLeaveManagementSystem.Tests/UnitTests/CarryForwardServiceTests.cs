using EmployeeLeaveManagementSystem.Services.Implementations;
using EmployeeLeaveManagementSystem.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace EmployeeLeaveManagementSystem.Tests.UnitTests;

public class CarryForwardServiceTests
{
    [Fact]
    public async Task ProcessCarryForward_ShouldCarryForwardEarnedLeaveWithCap()
    {
        var context = TestDbContextFactory.Create();
        var policyService = new LeavePolicyEngineService(context, new Mock<ILogger<LeavePolicyEngineService>>().Object, new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()));
        var service = new CarryForwardService(context, policyService, new Mock<ILogger<CarryForwardService>>().Object);

        var result = await service.ProcessCarryForwardAsync(2026, 2027);

        Assert.True(result.ProcessedEntries > 0);
        Assert.True(result.TotalCarriedForwardDays <= 10);
    }

    [Fact]
    public async Task ProcessCarryForward_ShouldNotDuplicateSameYearProcessing()
    {
        var context = TestDbContextFactory.Create();
        var policyService = new LeavePolicyEngineService(context, new Mock<ILogger<LeavePolicyEngineService>>().Object, new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()));
        var service = new CarryForwardService(context, policyService, new Mock<ILogger<CarryForwardService>>().Object);

        await service.ProcessCarryForwardAsync(2026, 2027);
        var result = await service.ProcessCarryForwardAsync(2026, 2027);

        Assert.Equal(0, result.ProcessedEntries);
    }
}
