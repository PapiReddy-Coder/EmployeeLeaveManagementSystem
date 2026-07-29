using Asp.Versioning;
using EmployeeLeaveManagementSystem.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using System.Reflection;

namespace EmployeeLeaveManagementSystem.Controllers;

[ApiController]
[ApiVersion("1.0")]
[ApiVersion("2.0")]
[Route("api/v{version:apiVersion}/system")]
[Authorize]
public class SystemController : ControllerBase
{
    private readonly IMemoryCache _cache;
    private readonly IWebHostEnvironment _environment;
    public SystemController(IMemoryCache cache, IWebHostEnvironment environment) { _cache = cache; _environment = environment; }

    [HttpGet("info")]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]
    public IActionResult Info()
    {
        var info = _cache.GetOrCreate("system:application-info", e =>
        {
            e.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
            var assembly = Assembly.GetExecutingAssembly().GetName();
            return new { application = "Employee Leave Management System", environment = _environment.EnvironmentName, framework = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription, assemblyVersion = assembly.Version?.ToString(), serverTimeUtc = DateTime.UtcNow };
        });
        return Ok(ApiResponse<object>.Ok(info!, "Application information retrieved successfully."));
    }

    [HttpGet("versions")]
    public IActionResult Versions() => Ok(ApiResponse<object>.Ok(new
    {
        defaultVersion = "v1", supportedVersions = new[] { "v1", "v2" },
        v1 = "Backward-compatible existing API behavior",
        v2 = "Enhanced responses, pagination, sorting, filtering, validation and optimized DTOs"
    }, "API version information retrieved successfully."));
}
