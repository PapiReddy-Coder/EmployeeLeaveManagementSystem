
using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Tests.TestHelpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace EmployeeLeaveManagementSystem.Tests.IntegrationTests;

public class LeaveWorkflowIntegrationTests
{
    [Fact]
    public async Task LeaveWorkflow_ShouldApplyAndApproveLeave()
    {
        var databaseName = $"LeaveWorkflowDb-{Guid.NewGuid()}";

        await using var factory = new TestWebApplicationFactory()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");

                builder.ConfigureServices(services =>
                {
                    var descriptors = services
                        .Where(d =>
                            d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>) ||
                            d.ServiceType == typeof(ApplicationDbContext))
                        .ToList();

                    foreach (var descriptor in descriptors)
                    {
                        services.Remove(descriptor);
                    }

                    services.AddDbContext<ApplicationDbContext>(options =>
                    {
                        options.UseInMemoryDatabase(databaseName);
                    });
                });
            });

        await SeedDatabaseAsync(factory);

        var client = factory.CreateClient();

        var employeeToken = await GetTokenAsync(
            client,
            "employee@company.com",
            "Employee@123");
        client.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue("Bearer", employeeToken);

        var leaveDate = GetNextWorkingDay(10);

        var applyJson = $$"""
{
  "leaveType": "CL",
  "fromDate": "{{leaveDate:yyyy-MM-dd}}",
  "toDate": "{{leaveDate:yyyy-MM-dd}}",
  "reason": "Integration test leave"
}
""";

        var applyResponse = await client.PostAsync(
            "/api/v1/Leave/apply",
            new StringContent(applyJson, Encoding.UTF8, "application/json"));

        var applyBody = await applyResponse.Content.ReadAsStringAsync();

        Assert.True(
            applyResponse.IsSuccessStatusCode,
            $"Leave apply failed. Status: {(int)applyResponse.StatusCode} " +
            $"{applyResponse.StatusCode}. Response: {applyBody}");

        var leaveId = ExtractIntFromJson(applyBody, "leaveId");

        var managerToken = await GetTokenAsync(
            client,
            "manager@company.com",
            "Manager@123");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", managerToken);

        var approveJson = """
{
  "managerRemarks": "Approved from integration test"
}
""";

        var approveResponse = await client.PutAsync(
            $"/api/v1/Leave/approve/{leaveId}",
            new StringContent(approveJson, Encoding.UTF8, "application/json"));

        var approveBody = await approveResponse.Content.ReadAsStringAsync();

        Assert.True(
            approveResponse.IsSuccessStatusCode,
            $"Leave approval failed. Status: {(int)approveResponse.StatusCode} " +
            $"{approveResponse.StatusCode}. Response: {approveBody}");

        // Continue existing test...
    }

    private static async Task SeedDatabaseAsync(WebApplicationFactory<Program> factory)
    {
        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();

        context.Departments.Add(new Department
        {
            DepartmentId = 1,
            DepartmentName = "IT",
            IsActive = true,
            CreatedDate = DateTime.UtcNow
        });

        context.Users.AddRange(
            new User
            {
                UserId = 1,
                FullName = "Admin User",
                Email = "admin@company.com",
                PasswordHash =
                    BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                Role = "Admin",
                IsActive = true,
                CreatedDate = DateTime.UtcNow
            },
            new User
            {
                UserId = 2,
                FullName = "Manager User",
                Email = "manager@company.com",
                PasswordHash =
                    BCrypt.Net.BCrypt.HashPassword("Manager@123"),
                Role = "Manager",
                IsActive = true,
                CreatedDate = DateTime.UtcNow
            },
            new User
            {
                UserId = 3,
                FullName = "Employee User",
                Email = "employee@company.com",
                PasswordHash =
                    BCrypt.Net.BCrypt.HashPassword("Employee@123"),
                Role = "Employee",
                ManagerId = 2,
                DepartmentId = 1,
                IsActive = true,
                CreatedDate = DateTime.UtcNow
            });

        context.LeavePolicies.AddRange(
            new LeavePolicy
            {
                LeaveType = "CL",
                LeaveTypeName = "Casual Leave",
                InitialBalance = 12,
                MonthlyAccrual = 1,
                MinimumNoticeDays = 1,
                IsActive = true
            },
            new LeavePolicy
            {
                LeaveType = "SL",
                LeaveTypeName = "Sick Leave",
                InitialBalance = 8,
                MonthlyAccrual = 0.5m,
                MinimumNoticeDays = 0,
                IsActive = true
            },
            new LeavePolicy
            {
                LeaveType = "EL",
                LeaveTypeName = "Earned Leave",
                InitialBalance = 15,
                MonthlyAccrual = 1.25m,
                MinimumNoticeDays = 7,
                IsActive = true
            });

        context.LeavePolicyConfigurations.Add(
            new LeavePolicyConfiguration
            {
                LeavePolicyConfigurationId = 1,
                PolicyName = "Default Organization Leave Policy",
                ScopeType = "Organization",
                DepartmentId = null,
                IsActive = true,
                CreatedDate = DateTime.UtcNow,
                Rules = new List<LeavePolicyRule>
                {
                new()
                {
                    LeavePolicyRuleId = 1,
                    LeaveType = "CL",
                    LeaveTypeName = "Casual Leave",
                    MaxLeaveDaysPerYear = 12,
                    MaxConsecutiveDaysPerRequest = 5,
                    MinimumNoticeDays = 1,
                    CarryForwardAllowed = false,
                    CarryForwardCapDays = 0,
                    IsActive = true
                }
                }
            });

        context.LeaveBalances.AddRange(
            new LeaveBalance
            {
                UserId = 3,
                LeaveType = "CL",
                TotalCredited = 12,
                Used = 0,
                AvailableBalance = 12,
                CreatedDate = DateTime.UtcNow
            },
            new LeaveBalance
            {
                UserId = 3,
                LeaveType = "SL",
                TotalCredited = 8,
                Used = 0,
                AvailableBalance = 8,
                CreatedDate = DateTime.UtcNow
            },
            new LeaveBalance
            {
                UserId = 3,
                LeaveType = "EL",
                TotalCredited = 15,
                Used = 0,
                AvailableBalance = 15,
                CreatedDate = DateTime.UtcNow
            });

        await context.SaveChangesAsync();
    }

    private static async Task<string> GetTokenAsync(
        HttpClient client,
        string email,
        string password)
    {
        var json = $$"""
    {
      "email": "{{email}}",
      "password": "{{password}}"
    }
    """;

        var response = await client.PostAsync(
            "/api/v1/Auth/login",
            new StringContent(json, Encoding.UTF8, "application/json"));

        var body = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.IsSuccessStatusCode,
            $"Login failed for {email}. " +
            $"Status: {(int)response.StatusCode} {response.StatusCode}. " +
            $"Response: {body}");

        using var document = JsonDocument.Parse(body);

        return document.RootElement
            .GetProperty("data")
            .GetProperty("token")
            .GetString()!;
    }

    private static int ExtractIntFromJson(string json, string propertyName)
    {
        using var document = JsonDocument.Parse(json);

        return document.RootElement
            .GetProperty("data")
            .GetProperty(propertyName)
            .GetInt32();
    }

    private static DateTime GetNextWorkingDay(int minimumDaysFromToday = 10)
    {
        var date = DateTime.Today.AddDays(minimumDaysFromToday);

        while (date.DayOfWeek == DayOfWeek.Saturday ||
               date.DayOfWeek == DayOfWeek.Sunday)
        {
            date = date.AddDays(1);
        }

        return date;
    }
}