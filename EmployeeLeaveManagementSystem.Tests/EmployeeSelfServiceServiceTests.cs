using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Implementations;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace EmployeeLeaveManagementSystem.Tests;

public class EmployeeSelfServiceServiceTests
{
    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new ApplicationDbContext(options);
    }
    private static EmployeeSelfServiceService CreateService(ApplicationDbContext db, Mock<IPasswordPolicyService>? password = null)
        => new(db, Mock.Of<IProfilePictureStorageService>(), (password ?? new Mock<IPasswordPolicyService>()).Object, Mock.Of<IAuditService>());

    [Fact]
    public async Task ProfileUpdate_RejectsUnderageDateOfBirth()
    {
        await using var db = CreateContext(); db.Users.Add(new User { UserId = 1, FullName = "Employee", Email = "employee@test.com", PasswordHash = "hash", Role = "Employee", IsActive = true }); await db.SaveChangesAsync();
        var action = () => CreateService(db).UpdatePersonalInformationAsync(1, new UpdatePersonalInformationRequest { DateOfBirth = DateTime.UtcNow.AddYears(-10) }, null);
        await action.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task ProfileUpdate_UpdatesOnlyCurrentUsersProfile()
    {
        await using var db = CreateContext();
        db.Users.AddRange(new User { UserId = 1, FullName = "One", Email = "one@test.com", PasswordHash = "x", Role = "Employee" }, new User { UserId = 2, FullName = "Two", Email = "two@test.com", PasswordHash = "x", Role = "Employee" }); await db.SaveChangesAsync();
        await CreateService(db).UpdateContactInformationAsync(1, new UpdateContactInformationRequest { PhoneNumber = "+91 9999999999", Address = "Hyderabad" }, null);
        (await db.EmployeeProfiles.SingleAsync()).UserId.Should().Be(1);
    }

    [Fact]
    public async Task ChangePassword_RejectsIncorrectCurrentPassword()
    {
        await using var db = CreateContext(); db.Users.Add(new User { UserId = 1, FullName = "Employee", Email = "employee@test.com", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Old@1234"), Role = "Employee" }); await db.SaveChangesAsync();
        var action = () => CreateService(db).ChangePasswordAsync(1, new ChangePasswordRequest { CurrentPassword = "Wrong", NewPassword = "New@1234", ConfirmNewPassword = "New@1234" }, null);
        await action.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task ChangePassword_UsesConfiguredPasswordPolicy()
    {
        await using var db = CreateContext(); db.Users.Add(new User { UserId = 1, FullName = "Employee", Email = "employee@test.com", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Old@1234"), Role = "Employee" }); await db.SaveChangesAsync();
        var policy = new Mock<IPasswordPolicyService>(); policy.Setup(x => x.ValidateAsync("New@1234", default)).Returns(Task.CompletedTask);
        await CreateService(db, policy).ChangePasswordAsync(1, new ChangePasswordRequest { CurrentPassword = "Old@1234", NewPassword = "New@1234", ConfirmNewPassword = "New@1234" }, null);
        policy.Verify(x => x.ValidateAsync("New@1234", default), Times.Once);
    }

    [Fact]
    public async Task LeaveHistory_AppliesUserDateTypeAndStatusFilters()
    {
        await using var db = CreateContext(); db.Users.AddRange(new User { UserId = 1, FullName = "One", Email = "one@test.com", PasswordHash = "x", Role = "Employee" }, new User { UserId = 2, FullName = "Two", Email = "two@test.com", PasswordHash = "x", Role = "Employee" });
        db.LeaveRequests.AddRange(
            new LeaveRequest { LeaveId = 1, UserId = 1, LeaveType = "CL", FromDate = new DateTime(2026,7,1), ToDate = new DateTime(2026,7,2), TotalDays=2, Reason="A", Status="Approved" },
            new LeaveRequest { LeaveId = 2, UserId = 1, LeaveType = "SL", FromDate = new DateTime(2026,7,3), ToDate = new DateTime(2026,7,3), TotalDays=1, Reason="B", Status="Pending" },
            new LeaveRequest { LeaveId = 3, UserId = 2, LeaveType = "CL", FromDate = new DateTime(2026,7,1), ToDate = new DateTime(2026,7,1), TotalDays=1, Reason="C", Status="Approved" }); await db.SaveChangesAsync();
        var result = await CreateService(db).SearchLeaveHistoryAsync(1, new LeaveHistorySearchRequest { FromDate = new DateTime(2026,7,1), ToDate = new DateTime(2026,7,31), LeaveType="CL", Status="Approved" });
        result.TotalRecords.Should().Be(1); result.Items.Single().LeaveId.Should().Be(1);
    }

    [Fact]
    public async Task Exports_ReturnCsvAndValidXlsxZip()
    {
        await using var db = CreateContext(); db.Users.Add(new User { UserId=1, FullName="One", Email="one@test.com", PasswordHash="x", Role="Employee" }); db.LeaveRequests.Add(new LeaveRequest { LeaveId=1, UserId=1, LeaveType="CL", FromDate=DateTime.Today, ToDate=DateTime.Today, TotalDays=1, Reason="Test", Status="Approved" }); await db.SaveChangesAsync();
        var service=CreateService(db); var csv=await service.ExportLeaveHistoryCsvAsync(1,new LeaveHistorySearchRequest(),null); var xlsx=await service.ExportLeaveHistoryExcelAsync(1,new LeaveHistorySearchRequest(),null);
        System.Text.Encoding.UTF8.GetString(csv).Should().Contain("LeaveId"); xlsx.Take(2).Should().Equal((byte)'P',(byte)'K');
    }
}
