using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeaveManagementSystem.Tests.TestHelpers;

public static class TestDbContextFactory
{
    public static ApplicationDbContext Create()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();

        SeedData(context);

        return context;
    }

    private static void SeedData(ApplicationDbContext context)
    {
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
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                Role = "Admin",
                IsActive = true,
                CreatedDate = DateTime.UtcNow
            },
            new User
            {
                UserId = 2,
                FullName = "Manager User",
                Email = "manager@company.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Manager@123"),
                Role = "Manager",
                IsActive = true,
                CreatedDate = DateTime.UtcNow
            },
            new User
            {
                UserId = 3,
                FullName = "Employee User",
                Email = "employee@company.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Employee@123"),
                Role = "Employee",
                ManagerId = 2,
                DepartmentId = 1,
                IsActive = true,
                CreatedDate = DateTime.UtcNow
            }
        );

        context.LeavePolicies.AddRange(
            new LeavePolicy { LeaveType = "CL", LeaveTypeName = "Casual Leave", InitialBalance = 12, MonthlyAccrual = 1, MinimumNoticeDays = 1, IsActive = true },
            new LeavePolicy { LeaveType = "SL", LeaveTypeName = "Sick Leave", InitialBalance = 8, MonthlyAccrual = 0.5m, MinimumNoticeDays = 0, IsActive = true },
            new LeavePolicy { LeaveType = "EL", LeaveTypeName = "Earned Leave", InitialBalance = 15, MonthlyAccrual = 1.25m, MinimumNoticeDays = 7, IsActive = true }
        );

        var orgPolicy = new LeavePolicyConfiguration
        {
            LeavePolicyConfigurationId = 1,
            PolicyName = "Default Organization Leave Policy",
            ScopeType = "Organization",
            DepartmentId = null,
            IsActive = true,
            CreatedDate = DateTime.UtcNow,
            Rules = new List<LeavePolicyRule>
            {
                new LeavePolicyRule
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
                },
                new LeavePolicyRule
                {
                    LeavePolicyRuleId = 2,
                    LeaveType = "SL",
                    LeaveTypeName = "Sick Leave",
                    MaxLeaveDaysPerYear = 8,
                    MaxConsecutiveDaysPerRequest = 3,
                    MinimumNoticeDays = 0,
                    CarryForwardAllowed = false,
                    CarryForwardCapDays = 0,
                    IsActive = true
                },
                new LeavePolicyRule
                {
                    LeavePolicyRuleId = 3,
                    LeaveType = "EL",
                    LeaveTypeName = "Earned Leave",
                    MaxLeaveDaysPerYear = 15,
                    MaxConsecutiveDaysPerRequest = 10,
                    MinimumNoticeDays = 7,
                    CarryForwardAllowed = true,
                    CarryForwardCapDays = 10,
                    IsActive = true
                }
            }
        };

        context.LeavePolicyConfigurations.Add(orgPolicy);

        context.LeaveBalances.AddRange(
            new LeaveBalance { UserId = 3, LeaveType = "CL", TotalCredited = 12, Used = 0, AvailableBalance = 12, CreatedDate = DateTime.UtcNow },
            new LeaveBalance { UserId = 3, LeaveType = "SL", TotalCredited = 8, Used = 0, AvailableBalance = 8, CreatedDate = DateTime.UtcNow },
            new LeaveBalance { UserId = 3, LeaveType = "EL", TotalCredited = 15, Used = 0, AvailableBalance = 15, CreatedDate = DateTime.UtcNow }
        );

        context.SaveChanges();
    }
}