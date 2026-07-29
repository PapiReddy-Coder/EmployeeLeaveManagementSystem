using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Tests.TestHelpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Text;

namespace EmployeeLeaveManagementSystem.Tests.IntegrationTests;

public class AuthIntegrationTests
{
    [Fact]
    public async Task Login_ShouldReturnSuccess_WhenCredentialsAreValid()
    {
        await using var factory = new TestWebApplicationFactory()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");

                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));

                    if (descriptor != null)
                        services.Remove(descriptor);

                    services.AddDbContext<ApplicationDbContext>(options =>
                    {
                        options.UseInMemoryDatabase("AuthTestDb");
                    });

                    var provider = services.BuildServiceProvider();

                    using var scope = provider.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    context.Database.EnsureDeleted();
                    context.Database.EnsureCreated();

                    context.Users.Add(new User
                    {
                        UserId = 1,
                        FullName = "Admin User",
                        Email = "admin@company.com",
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                        Role = "Admin",
                        IsActive = true,
                        CreatedDate = DateTime.UtcNow
                    });

                    context.SaveChanges();
                });
            });

        var client = factory.CreateClient();

        var json = """
        {
            "email": "admin@company.com",
            "password": "Admin@123"
        }
        """;

        var response = await client.PostAsync(
            "/api/v1/Auth/login",
            new StringContent(json, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_ShouldReturnUnauthorized_WhenPasswordIsWrong()
    {
        await using var factory = new TestWebApplicationFactory()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");

                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));

                    if (descriptor != null)
                        services.Remove(descriptor);

                    services.AddDbContext<ApplicationDbContext>(options =>
                    {
                        options.UseInMemoryDatabase("AuthInvalidTestDb");
                    });

                    var provider = services.BuildServiceProvider();

                    using var scope = provider.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    context.Database.EnsureDeleted();
                    context.Database.EnsureCreated();

                    context.Users.Add(new User
                    {
                        UserId = 1,
                        FullName = "Admin User",
                        Email = "admin@company.com",
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                        Role = "Admin",
                        IsActive = true,
                        CreatedDate = DateTime.UtcNow
                    });

                    context.SaveChanges();
                });
            });

        var client = factory.CreateClient();

        var json = """
        {
            "email": "admin@company.com",
            "password": "WrongPassword"
        }
        """;

        var response = await client.PostAsync(
            "/api/v1/Auth/login",
            new StringContent(json, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}