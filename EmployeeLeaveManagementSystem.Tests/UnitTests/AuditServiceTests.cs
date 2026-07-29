using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Services.Implementations;
using EmployeeLeaveManagementSystem.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace EmployeeLeaveManagementSystem.Tests.UnitTests;

public class AuditServiceTests
{
    [Fact]
    public async Task LogAsync_ShouldCreateAuditRecord()
    {
        var context = TestDbContextFactory.Create();
        var service = new AuditService(context, new Mock<ILogger<AuditService>>().Object);

        await service.LogAsync(new AuditCreateRequest
        {
            UserId = 1,
            UserName = "Admin User",
            ModuleName = "User",
            ActionName = "Role Assignment",
            EntityName = "User",
            EntityId = "3",
            PreviousValues = new { Role = "Employee" },
            UpdatedValues = new { Role = "Manager" }
        });

        var logs = await service.GetAuditLogsAsync(new AuditLogFilterRequest { UserId = 1, ModuleName = "User" });

        Assert.Single(logs);
        Assert.Equal("Role Assignment", logs[0].ActionName);
    }
}
