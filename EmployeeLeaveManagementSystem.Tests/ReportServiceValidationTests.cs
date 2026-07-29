using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Services.Implementations;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EmployeeLeaveManagementSystem.Tests;

public class ReportServiceValidationTests
{
    [Fact]
    public async Task Generate_RejectsUnsupportedReportType()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var context = new ApplicationDbContext(options);
        var audit = new Mock<IAuditService>();
        var environment = new Mock<IWebHostEnvironment>();
        environment.SetupGet(x => x.ContentRootPath).Returns(Path.GetTempPath());
        var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var service = new ReportService(context, audit.Object, configuration, environment.Object, NullLogger<ReportService>.Instance);

        var action = () => service.GenerateAsync(new GenerateReportRequest
        {
            ReportType = "Unknown", Format = "csv", FromDate = DateTime.Today, ToDate = DateTime.Today
        }, 1, "Admin");

        await action.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task Generate_RejectsInvalidDateRange()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var context = new ApplicationDbContext(options);
        var audit = new Mock<IAuditService>();
        var environment = new Mock<IWebHostEnvironment>();
        environment.SetupGet(x => x.ContentRootPath).Returns(Path.GetTempPath());
        var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var service = new ReportService(context, audit.Object, configuration, environment.Object, NullLogger<ReportService>.Instance);

        var action = () => service.GenerateAsync(new GenerateReportRequest
        {
            ReportType = "LeaveUtilization", Format = "xlsx", FromDate = DateTime.Today, ToDate = DateTime.Today.AddDays(-1)
        }, 1, "Admin");

        await action.Should().ThrowAsync<ArgumentException>();
    }
}
