using EmployeeLeaveManagementSystem.Helpers;

namespace EmployeeLeaveManagementSystem.Middleware;

public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-ID";
    private readonly RequestDelegate _next;
    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers.TryGetValue(HeaderName, out var supplied) && !string.IsNullOrWhiteSpace(supplied)
            ? supplied.ToString()
            : Guid.NewGuid().ToString("N");
        context.TraceIdentifier = correlationId;
        context.Items[HeaderName] = correlationId;
        CorrelationContext.Current = correlationId;
        context.Response.OnStarting(() => { context.Response.Headers[HeaderName] = correlationId; return Task.CompletedTask; });
        try { await _next(context); } finally { CorrelationContext.Current = null; }
    }
}
