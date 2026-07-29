using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<DashboardService> _logger;

    public DashboardService(ApplicationDbContext context, ILogger<DashboardService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<DashboardSummaryResponse> GetDashboardSummaryAsync(int userId, string role)
    {
        if (role != "Admin" && role != "Manager")
        {
            throw new UnauthorizedAccessException("Only Admin or Manager can access dashboard summary.");
        }

        var currentUtc = DateTime.UtcNow;
        var monthStart = new DateTime(currentUtc.Year, currentUtc.Month, 1);
        var nextMonthStart = monthStart.AddMonths(1);

        IQueryable<int> employeeUserIdsQuery;
        IQueryable<int> notificationUserIdsQuery;
        IQueryable<int> leaveUserIdsQuery;
        string scope;

        if (role == "Admin")
        {
            scope = "Organization-wide";
            employeeUserIdsQuery = _context.Users
                .Where(x => x.IsActive && x.Role == "Employee")
                .Select(x => x.UserId);

            leaveUserIdsQuery = _context.Users
                .Where(x => x.IsActive)
                .Select(x => x.UserId);

            notificationUserIdsQuery = _context.Users
                .Select(x => x.UserId);
        }
        else
        {
            scope = "Assigned team";
            employeeUserIdsQuery = _context.Users
                .Where(x => x.IsActive && x.Role == "Employee" && x.ManagerId == userId)
                .Select(x => x.UserId);

            leaveUserIdsQuery = employeeUserIdsQuery;

            notificationUserIdsQuery = _context.Users
                .Where(x => x.ManagerId == userId || x.UserId == userId)
                .Select(x => x.UserId);
        }

        var totalActiveEmployees = await employeeUserIdsQuery.CountAsync();

        var pendingLeaveRequestsCount = await _context.LeaveRequests
            .Where(x => x.Status == "Pending")
            .Where(x => leaveUserIdsQuery.Contains(x.UserId))
            .CountAsync();

        var approvedRequestsCurrentMonth = await _context.LeaveRequests
            .Where(x => x.Status == "Approved" && x.ApprovedDate.HasValue)
            .Where(x => x.ApprovedDate!.Value >= monthStart && x.ApprovedDate!.Value < nextMonthStart)
            .Where(x => leaveUserIdsQuery.Contains(x.UserId))
            .CountAsync();

        var rejectedRequestsCurrentMonth = await _context.LeaveRequests
            .Where(x => x.Status == "Rejected" && x.ApprovedDate.HasValue)
            .Where(x => x.ApprovedDate!.Value >= monthStart && x.ApprovedDate!.Value < nextMonthStart)
            .Where(x => leaveUserIdsQuery.Contains(x.UserId))
            .CountAsync();

        var totalNotificationsCount = await _context.Notifications
            .Where(x => notificationUserIdsQuery.Contains(x.UserId))
            .CountAsync();

        var unreadNotificationsCount = await _context.Notifications
            .Where(x => !x.IsRead)
            .Where(x => notificationUserIdsQuery.Contains(x.UserId))
            .CountAsync();

        _logger.LogInformation(
            "Dashboard summary generated. UserId {UserId}, Role {Role}, Scope {Scope}",
            userId,
            role,
            scope);

        return new DashboardSummaryResponse
        {
            Scope = scope,
            TotalActiveEmployees = totalActiveEmployees,
            PendingLeaveRequestsCount = pendingLeaveRequestsCount,
            ApprovedRequestsCurrentMonth = approvedRequestsCurrentMonth,
            RejectedRequestsCurrentMonth = rejectedRequestsCurrentMonth,
            TotalNotificationsCount = totalNotificationsCount,
            UnreadNotificationsCount = unreadNotificationsCount,
            CurrentMonth = currentUtc.ToString("MMMM yyyy"),
            GeneratedAt = currentUtc.ToLocalTime().ToString("dd-MM-yyyy hh:mm tt")
        };
    }
}
