using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Services.Implementations;
using EmployeeLeaveManagementSystem.Tests.TestHelpers;
using Microsoft.Extensions.Caching.Memory;

namespace EmployeeLeaveManagementSystem.Tests.UnitTests;

public class UserManagementServiceTests
{
    [Fact]
    public async Task RegisterUser_ShouldCreateUser_WithInitialLeaveBalances()
    {
        var context = TestDbContextFactory.Create();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var service = new UserManagementService(context, cache);

        var request = new RegisterUserRequest
        {
            FullName = "New Employee",
            Email = "newemployee@company.com",
            Password = "New@123",
            Role = "Employee",
            ManagerId = 2
        };

        var result = await service.RegisterUserAsync(request);

        Assert.NotNull(result);
        Assert.Equal("New Employee", result.FullName);
        Assert.Equal("Employee", result.Role);

        var balances = context.LeaveBalances
            .Where(x => x.UserId == result.UserId)
            .ToList();

        Assert.Equal(3, balances.Count);
    }

    [Fact]
    public async Task RegisterUser_ShouldThrow_WhenEmailAlreadyExists()
    {
        var context = TestDbContextFactory.Create();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var service = new UserManagementService(context, cache);

        var request = new RegisterUserRequest
        {
            FullName = "Duplicate Employee",
            Email = "employee@company.com",
            Password = "Employee@123",
            Role = "Employee",
            ManagerId = 2
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.RegisterUserAsync(request));
    }

    [Fact]
    public async Task AssignRole_ShouldUpdateUserRole()
    {
        var context = TestDbContextFactory.Create();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var service = new UserManagementService(context, cache);

        var request = new AssignRoleRequest
        {
            Role = "Manager"
        };

        var result = await service.AssignRoleAsync(3, request);

        Assert.Equal("Manager", result.Role);
    }

    [Fact]
    public async Task AssignManager_ShouldAssignManagerToEmployee()
    {
        var context = TestDbContextFactory.Create();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var service = new UserManagementService(context, cache);

        var request = new AssignManagerRequest
        {
            ManagerId = 2
        };

        var result = await service.AssignManagerAsync(3, request);

        Assert.Equal(2, result.ManagerId);
        Assert.Equal("Manager User", result.ManagerName);
    }

    [Fact]
    public async Task AssignManager_ShouldThrow_WhenUserAssignedAsOwnManager()
    {
        var context = TestDbContextFactory.Create();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var service = new UserManagementService(context, cache);

        var request = new AssignManagerRequest
        {
            ManagerId = 3
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AssignManagerAsync(3, request));
    }

    [Fact]
    public async Task UpdateStatus_ShouldDeactivateUser()
    {
        var context = TestDbContextFactory.Create();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var service = new UserManagementService(context, cache);

        var request = new UpdateUserStatusRequest
        {
            IsActive = false
        };

        var result = await service.UpdateStatusAsync(3, request);

        Assert.False(result.IsActive);
    }

    [Fact]
    public async Task GetUserRole_ShouldReturnRole_FromCacheOrDatabase()
    {
        var context = TestDbContextFactory.Create();
        var cache = new MemoryCache(new MemoryCacheOptions());

        var service = new UserManagementService(context, cache);

        var role = await service.GetUserRoleAsync(3);

        Assert.Equal("Employee", role);
    }
}