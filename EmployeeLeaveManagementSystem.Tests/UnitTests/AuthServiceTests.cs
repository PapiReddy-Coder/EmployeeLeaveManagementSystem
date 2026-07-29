using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Implementations;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using EmployeeLeaveManagementSystem.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace EmployeeLeaveManagementSystem.Tests.UnitTests;

public class AuthServiceTests
{
    [Fact]
    public async Task Login_ShouldReturnToken_WhenCredentialsAreValid()
    {
        var context = TestDbContextFactory.Create();

        var jwtMock = new Mock<IJwtService>();
        jwtMock
            .Setup(x => x.GenerateTokenAsync(
                It.IsAny<User>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((
                Token: "fake-jwt-token",
                ExpiresAt: DateTime.UtcNow.AddMinutes(60)
            ));

        var loggerMock = new Mock<ILogger<AuthService>>();

        var service = new AuthService(
            context,
            jwtMock.Object,
            loggerMock.Object);

        var request = new LoginRequest
        {
            Email = "admin@company.com",
            Password = "Admin@123"
        };

        var result = await service.LoginAsync(request);

        Assert.NotNull(result);
        Assert.Equal("fake-jwt-token", result.Token);
        Assert.Equal("Admin", result.Role);
        Assert.Equal("admin@company.com", result.Email);
    }

    [Fact]
    public async Task Login_ShouldThrowUnauthorized_WhenPasswordIsInvalid()
    {
        var context = TestDbContextFactory.Create();

        var jwtMock = new Mock<IJwtService>();
        var loggerMock = new Mock<ILogger<AuthService>>();

        var service = new AuthService(
            context,
            jwtMock.Object,
            loggerMock.Object);

        var request = new LoginRequest
        {
            Email = "admin@company.com",
            Password = "WrongPassword"
        };

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.LoginAsync(request));
    }

    [Fact]
    public async Task Login_ShouldThrowUnauthorized_WhenUserDoesNotExist()
    {
        var context = TestDbContextFactory.Create();

        var jwtMock = new Mock<IJwtService>();
        var loggerMock = new Mock<ILogger<AuthService>>();

        var service = new AuthService(
            context,
            jwtMock.Object,
            loggerMock.Object);

        var request = new LoginRequest
        {
            Email = "notfound@company.com",
            Password = "Admin@123"
        };

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.LoginAsync(request));
    }

    [Fact]
    public async Task Login_ShouldThrowUnauthorized_WhenUserIsInactive()
    {
        var context = TestDbContextFactory.Create();

        var user = context.Users.First(x => x.Email == "employee@company.com");
        user.IsActive = false;
        await context.SaveChangesAsync();

        var jwtMock = new Mock<IJwtService>();
        var loggerMock = new Mock<ILogger<AuthService>>();

        var service = new AuthService(
            context,
            jwtMock.Object,
            loggerMock.Object);

        var request = new LoginRequest
        {
            Email = "employee@company.com",
            Password = "Employee@123"
        };

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.LoginAsync(request));
    }
}