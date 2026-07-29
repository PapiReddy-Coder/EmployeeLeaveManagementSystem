using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class NotificationDispatcher : INotificationDispatcher
{
    private readonly ApplicationDbContext _context;
    private readonly IEmailService _emailService;
    private readonly IRealtimeNotificationService _realtimeNotificationService;
    private readonly ILogger<NotificationDispatcher> _logger;
    private readonly IFeatureToggleService? _features;

    public NotificationDispatcher(ApplicationDbContext context, IEmailService emailService, IRealtimeNotificationService realtimeNotificationService, ILogger<NotificationDispatcher> logger)
        : this(context, emailService, realtimeNotificationService, null, logger) { }

    public NotificationDispatcher(
        ApplicationDbContext context,
        IEmailService emailService,
        IRealtimeNotificationService realtimeNotificationService,
        IFeatureToggleService? features,
        ILogger<NotificationDispatcher> logger)
    {
        _context = context;
        _emailService = emailService;
        _realtimeNotificationService = realtimeNotificationService;
        _features = features;
        _logger = logger;
    }

    public async Task DispatchAsync(NotificationDispatchMessage message, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .Include(x => x.NotificationPreference)
            .FirstOrDefaultAsync(x => x.UserId == message.UserId && x.IsActive, cancellationToken);

        if (user == null)
        {
            _logger.LogWarning("Notification dispatch skipped because active user was not found. UserId {UserId}", message.UserId);
            return;
        }

        var preference = user.NotificationPreference ?? new NotificationPreference
        {
            UserId = user.UserId,
            EmailNotificationsEnabled = true,
            RealTimeNotificationsEnabled = true
        };

        if (preference.RealTimeNotificationsEnabled && (_features is null || await _features.IsEnabledAsync("signalrnotifications", true, cancellationToken)))
        {
            await _realtimeNotificationService.SendToUserAsync(user.UserId, message, cancellationToken);
            _logger.LogInformation("Real-time notification dispatched. UserId {UserId}, Title {Title}", user.UserId, message.Title);
        }

        if (preference.EmailNotificationsEnabled && (_features is null || await _features.IsEnabledAsync("emailnotifications", true, cancellationToken)))
        {
            var email = new EmailMessageDto
            {
                UserId = user.UserId,
                ToEmail = user.Email,
                ToName = user.FullName,
                Subject = message.EmailSubject ?? message.Title,
                HtmlBody = message.EmailHtmlBody ?? BuildDefaultHtml(user.FullName, message.Title, message.Message)
            };

            await _emailService.SendEmailAsync(email, cancellationToken);
        }
    }

    private static string BuildDefaultHtml(string userName, string title, string message)
    {
        return $@"
        <html>
        <body style='font-family:Arial, sans-serif; color:#333;'>
            <h2>{System.Net.WebUtility.HtmlEncode(title)}</h2>
            <p>Dear {System.Net.WebUtility.HtmlEncode(userName)},</p>
            <p>{System.Net.WebUtility.HtmlEncode(message)}</p>
            <hr />
            <p style='font-size:12px;color:#777;'>Employee Leave Management System</p>
        </body>
        </html>";
    }
}
