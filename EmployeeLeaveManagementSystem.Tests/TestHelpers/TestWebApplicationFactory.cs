using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EmployeeLeaveManagementSystem.Tests.TestHelpers;

public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    static TestWebApplicationFactory()
    {
        Environment.SetEnvironmentVariable(
            "JwtSettings__Key",
            "TestOnlyJwtSecretKeyForIntegrationTests123456789");

        Environment.SetEnvironmentVariable(
            "JwtSettings__Issuer",
            "EmployeeLeaveManagementSystem");

        Environment.SetEnvironmentVariable(
            "JwtSettings__Audience",
            "EmployeeLeaveManagementSystemUsers");

        Environment.SetEnvironmentVariable(
            "JwtSettings__ExpiryMinutes",
            "60");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
    }
}