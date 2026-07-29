using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly INotificationQueue? _notificationQueue;

    public NotificationService(ApplicationDbContext context, IMemoryCache cache, INotificationQueue? notificationQueue = null)
    {
        _context = context;
        _cache = cache;
        _notificationQueue = notificationQueue;
    }

    public async Task<NotificationResponse> SendNotificationAsync(int createdBy, SendNotificationRequest request)
    {
        var userExists = await _context.Users.AnyAsync(x => x.UserId == request.UserId && x.IsActive);
        if (!userExists)
        {
            throw new KeyNotFoundException("Active target user not found.");
        }

        var notification = new Notification
        {
            UserId = request.UserId,
            Title = request.Title,
            Message = request.Message,
            CreatedBy = createdBy,
            IsRead = false,
            CreatedDate = DateTime.UtcNow
        };

        _context.Notifications.Add(notification);
        await _context.SaveChangesAsync();

        _cache.Remove($"notifications_{request.UserId}");

        if (_notificationQueue != null)
        {
            await _notificationQueue.QueueAsync(new NotificationDispatchMessage
            {
                UserId = request.UserId,
                Title = request.Title,
                Message = request.Message,
                EmailSubject = request.Title,
                EmailHtmlBody = BuildNotificationHtml(request.Title, request.Message)
            });
        }

        return await GetNotificationResponseAsync(notification.NotificationId);
    }

    public async Task<List<NotificationResponse>> GetMyNotificationsAsync(int userId)
    {
        var cacheKey = $"notifications_{userId}";

        if (_cache.TryGetValue(cacheKey, out List<NotificationResponse>? cachedNotifications))
        {
            return cachedNotifications;
        }

        var notifications = await _context.Notifications
            .Include(x => x.User)
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedDate)
            .Select(x => new NotificationResponse
            {
                NotificationId = x.NotificationId,
                UserId = x.UserId,
                UserName = x.User.FullName,
                Title = x.Title,
                Message = x.Message,
                IsRead = x.IsRead,
                CreatedDate = x.CreatedDate.ToLocalTime().ToString("dd-MM-yyyy hh:mm tt"),
                ReadDate = x.ReadDate.HasValue
                    ? x.ReadDate.Value.ToLocalTime().ToString("dd-MM-yyyy hh:mm tt")
                    : null
            })
            .ToListAsync();

        _cache.Set(cacheKey, notifications, TimeSpan.FromMinutes(5));

        return notifications;
    }

    public async Task<NotificationResponse> MarkAsReadAsync(int userId, int notificationId)
    {
        var notification = await _context.Notifications
            .FirstOrDefaultAsync(x => x.NotificationId == notificationId && x.UserId == userId)
            ?? throw new KeyNotFoundException("Notification not found.");

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadDate = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            _cache.Remove($"notifications_{userId}");
        }

        return await GetNotificationResponseAsync(notification.NotificationId);
    }

    private async Task<NotificationResponse> GetNotificationResponseAsync(int notificationId)
    {
        return await _context.Notifications
            .Include(x => x.User)
            .Where(x => x.NotificationId == notificationId)
            .Select(x => new NotificationResponse
            {
                NotificationId = x.NotificationId,
                UserId = x.UserId,
                UserName = x.User.FullName,
                Title = x.Title,
                Message = x.Message,
                IsRead = x.IsRead,
                CreatedDate = x.CreatedDate.ToLocalTime().ToString("dd-MM-yyyy hh:mm tt"),
                ReadDate = x.ReadDate.HasValue ? x.ReadDate.Value.ToLocalTime().ToString("dd-MM-yyyy hh:mm tt") : null
            })
            .FirstAsync();
    }

    private static string BuildNotificationHtml(string title, string message)
    {
        return $@"
        <html>
        <body style='font-family:Arial, sans-serif; color:#333;'>
            <h2>{System.Net.WebUtility.HtmlEncode(title)}</h2>
            <p>{System.Net.WebUtility.HtmlEncode(message)}</p>
            <hr />
            <p style='font-size:12px;color:#777;'>Employee Leave Management System</p>
        </body>
        </html>";
    }
}
