using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Implementations;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Moq;

namespace EmployeeLeaveManagementSystem.Tests;

public class FeatureToggleServiceTests
{
    [Fact]
    public async Task IsEnabledAsync_ReturnsStoredStatus()
    {
        await using var db = CreateContext();
        db.FeatureToggles.Add(new FeatureToggle { FeatureKey = "documentuploads", DisplayName = "Documents", IsEnabled = false, CreatedBy = 1 });
        await db.SaveChangesAsync();
        var service = CreateService(db);

        Assert.False(await service.IsEnabledAsync("DocumentUploads", true));
    }

    [Fact]
    public async Task UpdateAsync_CannotDisableCriticalToggle()
    {
        await using var db = CreateContext();
        var entity = new FeatureToggle { FeatureKey = "criticalauditlogging", DisplayName = "Critical Audit", IsEnabled = true, IsCritical = true, CreatedBy = 1 };
        db.FeatureToggles.Add(entity);
        await db.SaveChangesAsync();
        var service = CreateService(db);
        var request = new UpdateFeatureToggleRequest { IsEnabled = false, RowVersion = Convert.ToBase64String(entity.RowVersion) };

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateAsync(entity.FeatureKey, request, 1, "Admin", null, null));
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new ApplicationDbContext(options);
    }

    private static FeatureToggleService CreateService(ApplicationDbContext db)
    {
        var audit = new Mock<IAuditService>();
        audit.Setup(x => x.LogAsync(It.IsAny<AuditCreateRequest>())).Returns(Task.CompletedTask);
        return new FeatureToggleService(db, new MemoryCache(new MemoryCacheOptions()), audit.Object);
    }
}
