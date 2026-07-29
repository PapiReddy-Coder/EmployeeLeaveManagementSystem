using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class ReportingDashboardService : IReportingDashboardService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ReportingDashboardService> _logger;

    public ReportingDashboardService(ApplicationDbContext context, ILogger<ReportingDashboardService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<AdminDashboardResponse> GetAdminDashboardAsync(DateTime? fromDate, DateTime? toDate)
    {
        var today = DateTime.UtcNow.Date;
        var from = (fromDate ?? new DateTime(today.Year, 1, 1)).Date;
        var toExclusive = (toDate ?? today).Date.AddDays(1);
        if (from >= toExclusive) throw new ArgumentException("From date must be on or before to date.");

        var leaves = _context.LeaveRequests.AsNoTracking()
            .Where(x => x.CreatedDate >= from && x.CreatedDate < toExclusive);

        var summary = new OrganizationLeaveSummary
        {
            ActiveEmployees = await _context.Users.CountAsync(x => x.IsActive && x.Role == "Employee"),
            TotalRequests = await leaves.CountAsync(),
            ApprovedRequests = await leaves.CountAsync(x => x.Status == "Approved"),
            PendingRequests = await leaves.CountAsync(x => x.Status.StartsWith("Pending")),
            RejectedRequests = await leaves.CountAsync(x => x.Status == "Rejected"),
            ApprovedLeaveDays = await leaves.Where(x => x.Status == "Approved").SumAsync(x => (decimal?)x.TotalDays) ?? 0
        };

        var departments = await _context.Departments.AsNoTracking()
            .Select(d => new { d.DepartmentId, d.DepartmentName })
            .ToListAsync();

        var departmentStats = new List<DepartmentLeaveStatistic>();
        foreach (var department in departments)
        {
            var employeeIds = _context.Users.Where(x => x.DepartmentId == department.DepartmentId && x.IsActive && x.Role == "Employee").Select(x => x.UserId);
            var departmentLeaves = leaves.Where(x => employeeIds.Contains(x.UserId));
            departmentStats.Add(new DepartmentLeaveStatistic
            {
                DepartmentId = department.DepartmentId,
                DepartmentName = department.DepartmentName,
                EmployeeCount = await employeeIds.CountAsync(),
                TotalRequests = await departmentLeaves.CountAsync(),
                ApprovedRequests = await departmentLeaves.CountAsync(x => x.Status == "Approved"),
                PendingRequests = await departmentLeaves.CountAsync(x => x.Status.StartsWith("Pending")),
                ApprovedLeaveDays = await departmentLeaves.Where(x => x.Status == "Approved").SumAsync(x => (decimal?)x.TotalDays) ?? 0
            });
        }

        var pendingSteps = _context.LeaveApprovalSteps.AsNoTracking().Where(x => x.Status == "Pending");
        var pendingOverview = new PendingApprovalOverview
        {
            TotalPending = await pendingSteps.CountAsync(),
            PendingLevel1 = await pendingSteps.CountAsync(x => x.LevelNumber == 1),
            PendingHigherLevels = await pendingSteps.CountAsync(x => x.LevelNumber > 1),
            OlderThanThreeDays = await pendingSteps.CountAsync(x => x.CreatedDate < DateTime.UtcNow.AddDays(-3))
        };

        var trendStart = new DateTime(today.Year, today.Month, 1).AddMonths(-11);
        var trendLeaves = await _context.LeaveRequests.AsNoTracking()
            .Where(x => x.CreatedDate >= trendStart)
            .Select(x => new { x.CreatedDate, x.Status, x.TotalDays })
            .ToListAsync();

        var trends = Enumerable.Range(0, 12).Select(offset => trendStart.AddMonths(offset)).Select(month =>
        {
            var next = month.AddMonths(1);
            var items = trendLeaves.Where(x => x.CreatedDate >= month && x.CreatedDate < next).ToList();
            return new MonthlyLeaveTrend
            {
                Month = month.ToString("MMM yyyy"),
                Submitted = items.Count,
                Approved = items.Count(x => x.Status == "Approved"),
                Rejected = items.Count(x => x.Status == "Rejected"),
                ApprovedDays = items.Where(x => x.Status == "Approved").Sum(x => x.TotalDays)
            };
        }).ToList();

        _logger.LogInformation("Administrator reporting dashboard generated for {FromDate} to {ToDate}", from, toExclusive.AddDays(-1));
        return new AdminDashboardResponse
        {
            OrganizationLeaveSummary = summary,
            DepartmentWiseLeaveStatistics = departmentStats.OrderBy(x => x.DepartmentName).ToList(),
            PendingApprovalOverview = pendingOverview,
            MonthlyLeaveTrends = trends,
            GeneratedAt = DateTime.UtcNow.ToString("dd-MM-yyyy hh:mm tt")
        };
    }

    public async Task<ManagerDashboardResponse> GetManagerDashboardAsync(int managerId)
    {
        var today = DateTime.UtcNow.Date;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var nextMonth = monthStart.AddMonths(1);
        var teamIds = _context.Users.Where(x => x.IsActive && x.ManagerId == managerId && x.Role == "Employee").Select(x => x.UserId);

        var delegatedOriginalApprovers = _context.LeaveApprovalSteps
            .Where(x => x.ApproverUserId == managerId && x.DelegationId != null && x.OriginalApproverUserId != null)
            .Select(x => x.OriginalApproverUserId!.Value);

        var pendingSteps = _context.LeaveApprovalSteps.AsNoTracking()
            .Include(x => x.LeaveRequest).ThenInclude(x => x.User)
            .Where(x => x.ApproverUserId == managerId && x.Status == "Pending");

        var upcomingEntities = await _context.LeaveRequests.AsNoTracking().Include(x => x.User)
            .Where(x => teamIds.Contains(x.UserId) && x.Status == "Approved" && x.ToDate >= today)
            .OrderBy(x => x.FromDate).Take(20).ToListAsync();
        var upcoming = upcomingEntities.Select(x => new UpcomingLeaveItem
        {
            LeaveId = x.LeaveId, EmployeeId = x.UserId, EmployeeName = x.User.FullName,
            LeaveType = x.LeaveType, FromDate = x.FromDate.ToString("dd-MM-yyyy"),
            ToDate = x.ToDate.ToString("dd-MM-yyyy"), TotalDays = x.TotalDays
        }).ToList();

        var approvalEntities = await pendingSteps.OrderBy(x => x.CreatedDate).Take(50).ToListAsync();
        var approvals = approvalEntities.Select(x => new PendingApprovalItem
        {
            LeaveId = x.LeaveId, EmployeeId = x.LeaveRequest.UserId, EmployeeName = x.LeaveRequest.User.FullName,
            LeaveType = x.LeaveRequest.LeaveType, FromDate = x.LeaveRequest.FromDate.ToString("dd-MM-yyyy"),
            ToDate = x.LeaveRequest.ToDate.ToString("dd-MM-yyyy"), TotalDays = x.LeaveRequest.TotalDays,
            Status = x.Status, CurrentLevel = x.LevelNumber
        }).ToList();

        var balances = await _context.LeaveBalances.AsNoTracking().Include(x => x.User)
            .Where(x => teamIds.Contains(x.UserId))
            .OrderBy(x => x.User.FullName).ThenBy(x => x.LeaveType)
            .Select(x => new TeamLeaveBalanceItem
            {
                EmployeeId = x.UserId, EmployeeName = x.User.FullName, LeaveType = x.LeaveType,
                AvailableBalance = x.AvailableBalance, Used = x.Used
            }).ToListAsync();

        return new ManagerDashboardResponse
        {
            TeamLeaveStatus = new TeamLeaveStatus
            {
                TeamMembers = await teamIds.CountAsync(),
                PendingRequests = await _context.LeaveRequests.CountAsync(x => teamIds.Contains(x.UserId) && x.Status.StartsWith("Pending")),
                ApprovedCurrentMonth = await _context.LeaveRequests.CountAsync(x => teamIds.Contains(x.UserId) && x.Status == "Approved" && x.ApprovedDate >= monthStart && x.ApprovedDate < nextMonth),
                EmployeesCurrentlyOnLeave = await _context.LeaveRequests.Where(x => teamIds.Contains(x.UserId) && x.Status == "Approved" && x.FromDate <= today && x.ToDate >= today).Select(x => x.UserId).Distinct().CountAsync()
            },
            UpcomingEmployeeLeaves = upcoming,
            PendingApprovals = approvals,
            TeamLeaveBalanceSummary = balances,
            GeneratedAt = DateTime.UtcNow.ToString("dd-MM-yyyy hh:mm tt")
        };
    }

    public async Task<EmployeeDashboardResponse> GetEmployeeDashboardAsync(int employeeId)
    {
        var today = DateTime.UtcNow.Date;
        var balanceEntities = await _context.LeaveBalances.AsNoTracking().Include(x => x.User)
            .Where(x => x.UserId == employeeId).ToListAsync();
        var balances = balanceEntities.Select(x => new LeaveBalanceResponse
        {
            UserId = x.UserId, EmployeeName = x.User.FullName, LeaveType = x.LeaveType,
            LeaveTypeName = x.LeaveType, TotalCredited = x.TotalCredited, Used = x.Used,
            AvailableBalance = x.AvailableBalance, UpdatedDate = x.UpdatedDate?.ToString("dd-MM-yyyy")
        }).ToList();

        var historyEntities = await _context.LeaveRequests.AsNoTracking().Include(x => x.User).Include(x => x.Manager)
            .Where(x => x.UserId == employeeId).OrderByDescending(x => x.CreatedDate).Take(20).ToListAsync();
        var history = historyEntities.Select(x => new LeaveHistoryResponse
        {
            LeaveId = x.LeaveId, UserId = x.UserId, EmployeeName = x.User.FullName,
            ManagerId = x.ManagerId, ManagerName = x.Manager?.FullName,
            LeaveType = x.LeaveType, LeaveTypeName = x.LeaveType,
            FromDate = x.FromDate.ToString("dd-MM-yyyy"), ToDate = x.ToDate.ToString("dd-MM-yyyy"),
            TotalDays = x.TotalDays, Reason = x.Reason, Status = x.Status, ManagerRemarks = x.ManagerRemarks,
            CreatedDate = x.CreatedDate.ToString("dd-MM-yyyy hh:mm tt"),
            ApprovedDate = x.ApprovedDate?.ToString("dd-MM-yyyy hh:mm tt"),
            CancelledDate = x.CancelledDate?.ToString("dd-MM-yyyy hh:mm tt")
        }).ToList();

        var upcomingEntities = await _context.LeaveRequests.AsNoTracking().Include(x => x.User)
            .Where(x => x.UserId == employeeId && x.Status == "Approved" && x.ToDate >= today)
            .OrderBy(x => x.FromDate).ToListAsync();
        var upcoming = upcomingEntities.Select(x => new UpcomingLeaveItem
        {
            LeaveId = x.LeaveId, EmployeeId = x.UserId, EmployeeName = x.User.FullName,
            LeaveType = x.LeaveType, FromDate = x.FromDate.ToString("dd-MM-yyyy"),
            ToDate = x.ToDate.ToString("dd-MM-yyyy"), TotalDays = x.TotalDays
        }).ToList();

        var notificationEntities = await _context.Notifications.AsNoTracking().Include(x => x.User)
            .Where(x => x.UserId == employeeId).OrderByDescending(x => x.CreatedDate).Take(10).ToListAsync();
        var notifications = notificationEntities.Select(x => new NotificationResponse
        {
            NotificationId = x.NotificationId, UserId = x.UserId, UserName = x.User.FullName,
            Title = x.Title, Message = x.Message, IsRead = x.IsRead,
            CreatedDate = x.CreatedDate.ToString("dd-MM-yyyy hh:mm tt"),
            ReadDate = x.ReadDate?.ToString("dd-MM-yyyy hh:mm tt")
        }).ToList();

        return new EmployeeDashboardResponse
        {
            LeaveBalance = balances,
            LeaveHistory = history,
            UpcomingApprovedLeaves = upcoming,
            RecentNotifications = notifications,
            GeneratedAt = DateTime.UtcNow.ToString("dd-MM-yyyy hh:mm tt")
        };
    }
}
