using System.Net;
using System.Text.Json;
using EmployeeLeaveManagementSystem.Helpers;

namespace EmployeeLeaveManagementSystem.Middleware;
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger) { _next = next; _logger = logger; }
    public async Task InvokeAsync(HttpContext context)
    {
        try { await _next(context); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception. Path={Path}, Method={Method}, CorrelationId={CorrelationId}", context.Request.Path, context.Request.Method, context.TraceIdentifier);
            var status = ex switch
            {
                UnauthorizedAccessException => (int)HttpStatusCode.Unauthorized,
                FeatureDisabledException => (int)HttpStatusCode.Forbidden,
                KeyNotFoundException => (int)HttpStatusCode.NotFound,
                InvalidOperationException or ArgumentException => (int)HttpStatusCode.BadRequest,
                _ => (int)HttpStatusCode.InternalServerError
            };
            var message = status == 500 ? "An unexpected error occurred. Use the correlation ID when contacting support." : ex.Message;
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(ApiResponse<object>.Fail(message, status)));
        }
    }
}
