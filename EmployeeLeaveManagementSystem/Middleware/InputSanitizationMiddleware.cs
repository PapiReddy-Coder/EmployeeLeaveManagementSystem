using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using EmployeeLeaveManagementSystem.Helpers;

namespace EmployeeLeaveManagementSystem.Middleware;

public class InputSanitizationMiddleware
{
    private static readonly Regex SuspiciousInputRegex = new(
        "(<\\s*script|javascript:|onerror\\s*=|onload\\s*=|<\\s*iframe|<\\s*object|<\\s*embed|\\bunion\\s+select\\b|\\bdrop\\s+table\\b)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly RequestDelegate _next;
    private readonly ILogger<InputSanitizationMiddleware> _logger;

    public InputSanitizationMiddleware(RequestDelegate next, ILogger<InputSanitizationMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (ContainsSuspiciousText(context.Request.QueryString.Value))
        {
            await RejectRequestAsync(context, "Invalid query string input detected.");
            return;
        }

        if (context.Request.ContentLength > 0 && IsTextBasedContent(context.Request.ContentType))
        {
            context.Request.EnableBuffering();

            using var reader = new StreamReader(
                context.Request.Body,
                Encoding.UTF8,
                detectEncodingFromByteOrderMarks: false,
                leaveOpen: true);

            var body = await reader.ReadToEndAsync();
            context.Request.Body.Position = 0;

            if (ContainsSuspiciousText(body))
            {
                await RejectRequestAsync(context, "Invalid request body input detected.");
                return;
            }
        }

        await _next(context);
    }

    private static bool IsTextBasedContent(string? contentType)
    {
        if (string.IsNullOrWhiteSpace(contentType))
        {
            return false;
        }

        return contentType.Contains("application/json", StringComparison.OrdinalIgnoreCase)
            || contentType.Contains("text/", StringComparison.OrdinalIgnoreCase)
            || contentType.Contains("application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase);
    }

    private static bool ContainsSuspiciousText(string? value)
    {
        return !string.IsNullOrWhiteSpace(value) && SuspiciousInputRegex.IsMatch(value);
    }

    private async Task RejectRequestAsync(HttpContext context, string message)
    {
        _logger.LogWarning(
            "Request rejected by input sanitization middleware. Path: {Path}, Method: {Method}",
            context.Request.Path,
            context.Request.Method);

        context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
        context.Response.ContentType = "application/json";

        await context.Response.WriteAsync(JsonSerializer.Serialize(ApiResponse<object>.Fail(message)));
    }
}
