using Asp.Versioning;
using EmployeeLeaveManagementSystem.BackgroundServices;
using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.Configuration;
using EmployeeLeaveManagementSystem.Helpers;
using EmployeeLeaveManagementSystem.Hubs;
using EmployeeLeaveManagementSystem.Middleware;
using EmployeeLeaveManagementSystem.Services.Implementations;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using System.Reflection;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// ------------------------------------------------------------
// Logging
// ------------------------------------------------------------
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(
        "Logs/log-.txt",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30)
    .CreateLogger();

builder.Host.UseSerilog();

// ------------------------------------------------------------
// Controllers and standardized validation responses
// ------------------------------------------------------------
builder.Services
    .AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .Select(entry => new ApiError
                {
                    Field = entry.Key,
                    Messages = entry.Value!.Errors
                        .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage)
                            ? "Invalid value."
                            : error.ErrorMessage)
                        .ToList()
                })
                .ToList();

            var response = ApiResponse<object>.Fail(
                "Validation failed.",
                StatusCodes.Status400BadRequest,
                errors);

            return new BadRequestObjectResult(response);
        };
    });

// ------------------------------------------------------------
// Document storage
// ------------------------------------------------------------
builder.Services.Configure<DocumentStorageOptions>(builder.Configuration.GetSection(DocumentStorageOptions.SectionName));

// ------------------------------------------------------------
// Caching
// ------------------------------------------------------------
builder.Services.AddResponseCaching();
builder.Services.AddMemoryCache();

// ------------------------------------------------------------
// SignalR
// ------------------------------------------------------------
builder.Services.AddSignalR();
builder.Services.AddHttpContextAccessor();

// ------------------------------------------------------------
// Health monitoring
// ------------------------------------------------------------
builder.Services
    .AddHealthChecks()
    .AddDbContextCheck<ApplicationDbContext>(
        name: "sql-server",
        tags: new[] { "database", "ready" });

// ------------------------------------------------------------
// API versioning - URL segment strategy
// ------------------------------------------------------------
builder.Services
    .AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1, 0);
        options.AssumeDefaultVersionWhenUnspecified = true;
        options.ReportApiVersions = true;
        options.ApiVersionReader = new UrlSegmentApiVersionReader();
    })
    .AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'V";
        options.SubstituteApiVersionInUrl = true;
    });

// ------------------------------------------------------------
// Rate limiting
// Global APIs: 100 requests/minute
// Login API: 10 requests/minute
// Report generation/regeneration: 5 requests/10 minutes
// ------------------------------------------------------------
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/json";

        var correlationId =
            context.HttpContext.Items["CorrelationId"]?.ToString()
            ?? context.HttpContext.TraceIdentifier;

        var response = ApiResponse<object>.Fail(
            "Too many requests. Please retry later.",
            StatusCodes.Status429TooManyRequests);

        response.CorrelationId = correlationId;

        await context.HttpContext.Response.WriteAsJsonAsync(
            response,
            cancellationToken);
    };

    // Named policy used by:
    // [EnableRateLimiting("LoginPolicy")]
    options.AddPolicy("LoginPolicy", httpContext =>
    {
        var clientKey = GetRateLimitClientKey(httpContext);

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: $"login:{clientKey}",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                AutoReplenishment = true
            });
    });

    // Named policy used by:
    // [EnableRateLimiting("ReportGenerationPolicy")]
    options.AddPolicy("ReportGenerationPolicy", httpContext =>
    {
        var clientKey = GetRateLimitClientKey(httpContext);

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: $"report-generation:{clientKey}",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                AutoReplenishment = true
            });
    });

    // Optional named global policy.
    options.AddPolicy("GlobalPolicy", httpContext =>
    {
        var clientKey = GetRateLimitClientKey(httpContext);

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: $"global-policy:{clientKey}",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 100,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                AutoReplenishment = true
            });
    });

    // Applies automatically to endpoints that do not use a named policy.
    options.GlobalLimiter =
        PartitionedRateLimiter.Create<HttpContext, string>(
            httpContext =>
            {
                var path =
                    httpContext.Request.Path.Value?.ToLowerInvariant()
                    ?? string.Empty;

                var method = httpContext.Request.Method;
                var clientKey = GetRateLimitClientKey(httpContext);

                var isLoginRequest =
                    HttpMethods.IsPost(method) &&
                    path.EndsWith(
                        "/auth/login",
                        StringComparison.OrdinalIgnoreCase);

                if (isLoginRequest)
                {
                    return RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: $"login-global:{clientKey}",
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 10,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0,
                            QueueProcessingOrder =
                                QueueProcessingOrder.OldestFirst,
                            AutoReplenishment = true
                        });
                }

                var isReportGeneration =
                    HttpMethods.IsPost(method) &&
                    (
                        path.EndsWith(
                            "/reports/generate",
                            StringComparison.OrdinalIgnoreCase)
                        ||
                        (
                            path.Contains(
                                "/reports/",
                                StringComparison.OrdinalIgnoreCase)
                            &&
                            path.EndsWith(
                                "/regenerate",
                                StringComparison.OrdinalIgnoreCase)
                        )
                    );

                if (isReportGeneration)
                {
                    return RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey:
                            $"report-generation-global:{clientKey}",
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 5,
                            Window = TimeSpan.FromMinutes(10),
                            QueueLimit = 0,
                            QueueProcessingOrder =
                                QueueProcessingOrder.OldestFirst,
                            AutoReplenishment = true
                        });
                }

                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: $"global:{clientKey}",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 100,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        QueueProcessingOrder =
                            QueueProcessingOrder.OldestFirst,
                        AutoReplenishment = true
                    });
            });
});

// ------------------------------------------------------------
// Database
// ------------------------------------------------------------
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// ------------------------------------------------------------
// Application services
// ------------------------------------------------------------
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ILeaveService, LeaveService>();
builder.Services.AddScoped<IUserManagementService, UserManagementService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<ILeaveAccrualService, LeaveAccrualService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IRealtimeNotificationService, RealtimeNotificationService>();
builder.Services.AddScoped<INotificationPreferenceService, NotificationPreferenceService>();
builder.Services.AddScoped<INotificationDispatcher, NotificationDispatcher>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();
builder.Services.AddScoped<ILeavePolicyEngineService, LeavePolicyEngineService>();
builder.Services.AddScoped<IHolidayCalendarService, HolidayCalendarService>();
builder.Services.AddScoped<ICarryForwardService, CarryForwardService>();
builder.Services.AddScoped<IWorkflowEngineService, WorkflowEngineService>();
builder.Services.AddScoped<IApprovalDelegationService, ApprovalDelegationService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IReportingDashboardService, ReportingDashboardService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IScheduledReportService, ScheduledReportService>();
builder.Services.AddScoped<IFileStorageService, LocalFileStorageService>();
builder.Services.AddScoped<ILeaveAttachmentService, LeaveAttachmentService>();
builder.Services.AddScoped<ISystemConfigurationService, SystemConfigurationService>();
builder.Services.AddScoped<IFeatureToggleService, FeatureToggleService>();
builder.Services.AddScoped<IPasswordPolicyService, PasswordPolicyService>();
builder.Services.AddScoped<IProfilePictureStorageService, LocalProfilePictureStorageService>();
builder.Services.AddScoped<IEmployeeSelfServiceService, EmployeeSelfServiceService>();

// ------------------------------------------------------------
// Queues and hosted services
// ------------------------------------------------------------
builder.Services.AddSingleton<INotificationQueue, NotificationQueue>();

builder.Services.AddHostedService<LeaveAccrualHostedService>();
builder.Services.AddHostedService<NotificationQueueHostedService>();
builder.Services.AddHostedService<CarryForwardHostedService>();
builder.Services.AddHostedService<DelegationStatusHostedService>();
builder.Services.AddHostedService<ScheduledReportHostedService>();

// ------------------------------------------------------------
// JWT authentication
// ------------------------------------------------------------
var jwtKey = builder.Configuration["JwtSettings:Key"]
    ?? throw new InvalidOperationException(
        "JWT key is missing. Store it using User Secrets for local development " +
        "or environment variables for deployment. Example: " +
        "dotnet user-secrets set \"JwtSettings:Key\" \"your-strong-secret-key\"");

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.SaveToken = true;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
            ValidAudience = builder.Configuration["JwtSettings:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;

                if (!string.IsNullOrEmpty(accessToken) &&
                    path.StartsWithSegments("/hubs/notifications"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// ------------------------------------------------------------
// Swagger / OpenAPI for V1 and V2
// ------------------------------------------------------------
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Employee Leave Management API",
        Version = "v1"
    });

    options.CustomSchemaIds(type => type.FullName);

    options.AddSecurityDefinition("Bearer",
        new Microsoft.OpenApi.Models.OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = Microsoft.OpenApi.Models.ParameterLocation.Header,
            Description = "Enter the JWT bearer token."
        });

    options.AddSecurityRequirement(
        new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
        {
            {
                new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Reference = new Microsoft.OpenApi.Models.OpenApiReference
                    {
                        Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });
});

var app = builder.Build();

// ------------------------------------------------------------
// Middleware pipeline
// ------------------------------------------------------------
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

// Correlation ID must run before logging and exception handling so that
// every log entry and standardized error response can use the same ID.
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseSwagger();

app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint(
        "/swagger/v1/swagger.json",
        "Employee Leave Management API v1");

    options.SwaggerEndpoint(
        "/swagger/v2/swagger.json",
        "Employee Leave Management API v2");
});

app.UseHttpsRedirection();
app.UseResponseCaching();

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<InputSanitizationMiddleware>();

app.UseAuthentication();

// Rate limiting runs after authentication so authenticated user identity
// can be used as the partition key.
app.UseRateLimiter();

app.UseAuthorization();

// ------------------------------------------------------------
// Endpoints
// ------------------------------------------------------------
app.MapHealthChecks("/health");
app.MapHub<NotificationHub>("/hubs/notifications");
app.MapControllers();

app.Run();

static string GetRateLimitClientKey(HttpContext httpContext)
{
    if (httpContext.User?.Identity?.IsAuthenticated == true)
    {
        return httpContext.User.FindFirst("sub")?.Value
            ?? httpContext.User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? httpContext.User.Identity.Name
            ?? httpContext.Connection.RemoteIpAddress?.ToString()
            ?? "authenticated-client";
    }

    return httpContext.Connection.RemoteIpAddress?.ToString()
        ?? "anonymous-client";
}

public partial class Program
{
}
