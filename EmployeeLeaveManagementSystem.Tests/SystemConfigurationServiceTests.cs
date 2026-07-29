using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Implementations;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Moq;

namespace EmployeeLeaveManagementSystem.Tests;

public class SystemConfigurationServiceTests
{
    [Fact]
    public async Task GetValueAsync_ReturnsDatabaseValue()
    {
        await using var db = CreateContext();
        db.SystemConfigurations.Add(new SystemConfiguration
        {
            ConfigurationKey = "password.minimumlength",
            ConfigurationValue = "12",
            DataType = "Integer",
            Category = "PasswordPolicy",
            CreatedBy = 1
        });
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var value = await service.GetValueAsync("Password.MinimumLength", 8);

        Assert.Equal(12, value);
    }

    [Fact]
    public async Task CreateAsync_RejectsInvalidTypedValue()
    {
        await using var db = CreateContext();
        var service = CreateService(db);
        var request = new CreateSystemConfigurationRequest
        {
            Key = "test.integer",
            Value = "not-a-number",
            DataType = "Integer",
            Category = "Test"
        };

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(request, 1, "Admin", null, null));
    }

    [Fact]
    public async Task PasswordPolicy_UsesDynamicConfiguration()
    {
        await using var db = CreateContext();
        db.SystemConfigurations.AddRange(
            Item("password.minimumlength", "10", "Integer"),
            Item("password.requireuppercase", "true", "Boolean"),
            Item("password.requirelowercase", "true", "Boolean"),
            Item("password.requirenumeric", "true", "Boolean"),
            Item("password.requirespecialcharacter", "true", "Boolean"));
        await db.SaveChangesAsync();
        var policy = new PasswordPolicyService(CreateService(db));

        await Assert.ThrowsAsync<ArgumentException>(() => policy.ValidateAsync("weakpass"));
        await policy.ValidateAsync("Strong@1234");
    }

    private static SystemConfiguration Item(string key, string value, string type) => new()
    {
        ConfigurationKey = key, ConfigurationValue = value, DataType = type, Category = "Test", CreatedBy = 1
    };

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new ApplicationDbContext(options);
    }

    private static SystemConfigurationService CreateService(ApplicationDbContext db)
    {
        var audit = new Mock<IAuditService>();
        audit.Setup(x => x.LogAsync(It.IsAny<AuditCreateRequest>())).Returns(Task.CompletedTask);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();
        return new SystemConfigurationService(db, new MemoryCache(new MemoryCacheOptions()), audit.Object, configuration);
    }
}
