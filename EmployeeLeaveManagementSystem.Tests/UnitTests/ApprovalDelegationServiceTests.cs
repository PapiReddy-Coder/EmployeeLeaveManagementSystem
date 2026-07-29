using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Services.Implementations;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using EmployeeLeaveManagementSystem.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace EmployeeLeaveManagementSystem.Tests.UnitTests;

public class ApprovalDelegationServiceTests
{
    [Fact]
    public async Task CreateDelegation_ShouldRejectSelfDelegation()
    {
        var context = TestDbContextFactory.Create();
        var service = new ApprovalDelegationService(context, new Mock<IAuditService>().Object, new Mock<ILogger<ApprovalDelegationService>>().Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateDelegationAsync(new CreateDelegationRequest
        {
            FromManagerId = 2,
            ToManagerId = 2,
            StartDate = DateTime.Today,
            EndDate = DateTime.Today.AddDays(2)
        }, 1, "Admin"));
    }

    [Fact]
    public async Task ResolveActiveDelegate_ShouldReturnDelegate_WhenActive()
    {
        var context = TestDbContextFactory.Create();
        context.Users.Add(new User
        {
            UserId = 4,
            FullName = "Delegate Manager",
            Email = "delegate@company.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Delegate@123"),
            Role = "Manager",
            IsActive = true,
            CreatedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var service = new ApprovalDelegationService(context, new Mock<IAuditService>().Object, new Mock<ILogger<ApprovalDelegationService>>().Object);
        await service.CreateDelegationAsync(new CreateDelegationRequest
        {
            FromManagerId = 2,
            ToManagerId = 4,
            StartDate = DateTime.Today,
            EndDate = DateTime.Today.AddDays(3),
            Reason = "Testing"
        }, 1, "Admin");

        var delegateId = await service.ResolveActiveDelegateAsync(2, DateTime.Today);

        Assert.Equal(4, delegateId);
    }
}
