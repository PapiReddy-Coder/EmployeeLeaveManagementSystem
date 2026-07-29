using System.Diagnostics;
using System.Security.Claims;

namespace EmployeeLeaveManagementSystem.Middleware;

public sealed class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;
    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger) { _next = next; _logger = logger; }

    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();
        try { await _next(context); }
        finally
        {
            sw.Stop();
            _logger.LogInformation("HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs} ms. UserId={UserId}, Role={Role}, CorrelationId={CorrelationId}, IP={IP}",
                context.Request.Method, context.Request.Path, context.Response.StatusCode, sw.ElapsedMilliseconds,
                context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous",
                context.User.FindFirstValue(ClaimTypes.Role) ?? "none", context.TraceIdentifier,
                context.Connection.RemoteIpAddress?.ToString());
        }
    }
}
