using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class LeaveService : ILeaveService
{
    private readonly ApplicationDbContext _context;
    private readonly INotificationService _notificationService;
    private readonly ILogger<LeaveService> _logger;
    private readonly IConfiguration? _configuration;
    private readonly ILeavePolicyEngineService? _leavePolicyEngineService;
    private readonly IWorkflowEngineService? _workflowEngineService;
    private readonly IAuditService? _auditService;

    public LeaveService(ApplicationDbContext context, INotificationService notificationService, ILogger<LeaveService> logger, IConfiguration? configuration = null, ILeavePolicyEngineService? leavePolicyEngineService = null, IWorkflowEngineService? workflowEngineService = null, IAuditService? auditService = null)
    {
        _context = context;
        _notificationService = notificationService;
        _logger = logger;
        _configuration = configuration;
        _leavePolicyEngineService = leavePolicyEngineService;
        _workflowEngineService = workflowEngineService;
        _auditService = auditService;
    }

    public async Task<ApplyLeaveResponse> ApplyLeaveAsync(int userId, ApplyLeaveRequest request)
    {
        _logger.LogInformation("Leave apply request started. UserId {UserId}, LeaveType {LeaveType}, FromDate {FromDate}, ToDate {ToDate}", userId, request.LeaveType, request.FromDate, request.ToDate);
        var employee = await _context.Users.FirstOrDefaultAsync(x => x.UserId == userId && x.IsActive)
                       ?? throw new UnauthorizedAccessException("Active user not found.");

        var policy = await GetActivePolicyAsync(request.LeaveType);
        var fromDate = request.FromDate.Date;
        var toDate = request.ToDate.Date;

        ValidateDateRange(fromDate, toDate);

        decimal totalDays;
        if (_leavePolicyEngineService != null)
        {
            var validationResult = await _leavePolicyEngineService.ValidateLeaveRequestAsync(userId, request.LeaveType, fromDate, toDate);
            if (!validationResult.IsValid)
            {
                _logger.LogWarning("Leave apply failed by policy engine. UserId {UserId}, Reason {Reason}", userId, validationResult.Message);
                throw new InvalidOperationException(validationResult.Message);
            }

            totalDays = validationResult.TotalWorkingDays;
        }
        else
        {
            ValidateMinimumNoticePeriod(policy, fromDate);
            totalDays = CalculateWorkingDays(fromDate, toDate);
        }

        if (totalDays <= 0)
        {
            _logger.LogWarning(
                "Leave apply failed because date range contains no working days. UserId {UserId}, FromDate {FromDate}, ToDate {ToDate}", userId, fromDate, toDate);

            throw new InvalidOperationException("Leave duration should contain at least one working day. Weekends and holidays are excluded.");
        }

        await ValidateNoOverlapAsync(userId, fromDate, toDate);
        await ValidateBalanceAsync(userId, request.LeaveType, totalDays);

        var leave = new LeaveRequest
        {
            UserId = userId,
            ManagerId = employee.ManagerId,
            LeaveType = request.LeaveType,
            FromDate = fromDate,
            ToDate = toDate,
            TotalDays = totalDays,
            Reason = request.Reason,
            Status = "Pending",
            CreatedDate = DateTime.UtcNow,
            User = employee
        };

        _context.LeaveRequests.Add(leave);
        await _context.SaveChangesAsync();

        if (_workflowEngineService != null)
        {
            await _workflowEngineService.CreateApprovalStepsAsync(leave);
        }

        if (_auditService != null)
        {
            await _auditService.LogAsync(new AuditCreateRequest
            {
                UserId = userId,
                UserName = employee.FullName,
                ModuleName = "Leave",
                ActionName = "Submitted",
                EntityName = nameof(LeaveRequest),
                EntityId = leave.LeaveId.ToString(),
                UpdatedValues = new { leave.LeaveId, leave.LeaveType, leave.FromDate, leave.ToDate, leave.TotalDays, leave.Status }
            });
        }

        _logger.LogInformation("Leave request created successfully. LeaveId {LeaveId}, UserId {UserId}, TotalDays {TotalDays}", leave.LeaveId, userId, leave.TotalDays);

        await _notificationService.SendNotificationAsync(userId, new SendNotificationRequest
        {
            UserId = userId,
            Title = "Leave Request Submitted",
            Message = $"Your {policy.LeaveTypeName} request from {fromDate:dd-MM-yyyy} to {toDate:dd-MM-yyyy} has been submitted."
        });

        if (employee.ManagerId.HasValue)
        {
            await _notificationService.SendNotificationAsync(userId, new SendNotificationRequest
            {
                UserId = employee.ManagerId.Value,
                Title = "New Leave Request Pending",
                Message = $"{employee.FullName} has applied for {policy.LeaveTypeName}. Please review the request."
            });
        }

        await NotifyAdminsIfPendingThresholdExceededAsync();

        return new ApplyLeaveResponse
        {
            LeaveId = leave.LeaveId,
            LeaveType = leave.LeaveType,
            LeaveTypeName = policy.LeaveTypeName,
            FromDate = leave.FromDate.ToString("dd-MM-yyyy"),
            ToDate = leave.ToDate.ToString("dd-MM-yyyy"),
            TotalDays = leave.TotalDays,
            Status = leave.Status,
            CreatedDate = leave.CreatedDate.ToLocalTime().ToString("dd-MM-yyyy hh:mm tt")
        };
    }

    public async Task<List<LeaveHistoryResponse>> GetLeaveHistoryAsync(int userId, string role)
    {
        var query = _context.LeaveRequests
            .Include(x => x.User)
            .Include(x => x.Manager)
            .AsQueryable();

        if (role == "Employee")
        {
            query = query.Where(x => x.UserId == userId);
        }
        else if (role == "Manager")
        {
            query = query.Where(x => x.UserId == userId || x.User.ManagerId == userId);
        }

        var leaves = await query
            .OrderByDescending(x => x.CreatedDate)
            .ToListAsync();

        return leaves.Select(MapLeaveResponse).ToList();
    }

    public async Task<LeaveHistoryResponse> CancelPendingLeaveAsync(int userId, int leaveId, CancelLeaveRequest request)
    {
        var leave = await _context.LeaveRequests
            .Include(x => x.User)
            .Include(x => x.Manager)
            .FirstOrDefaultAsync(x => x.LeaveId == leaveId && x.UserId == userId)
            ?? throw new KeyNotFoundException("Leave request not found.");

        if (leave.Status != "Pending")
        {
            throw new InvalidOperationException("Only pending leave requests can be cancelled.");
        }

        leave.Status = "Cancelled";
        leave.CancelledBy = userId;
        leave.CancelledDate = DateTime.UtcNow;
        leave.CancelRemarks = request.Remarks;

        await _context.SaveChangesAsync();

        if (_auditService != null)
        {
            await _auditService.LogAsync(new AuditCreateRequest
            {
                UserId = userId,
                UserName = leave.User.FullName,
                ModuleName = "Leave",
                ActionName = "Cancelled",
                EntityName = nameof(LeaveRequest),
                EntityId = leave.LeaveId.ToString(),
                UpdatedValues = new { leave.Status, leave.CancelledBy, leave.CancelledDate, leave.CancelRemarks }
            });
        }

        _logger.LogInformation("Leave request cancelled. LeaveId {LeaveId}, UserId {UserId}", leave.LeaveId, userId);

        await _notificationService.SendNotificationAsync(userId, new SendNotificationRequest
        {
            UserId = userId,
            Title = "Leave Request Cancelled",
            Message = $"Your leave request #{leave.LeaveId} has been cancelled."
        });

        if (leave.ManagerId.HasValue)
        {
            await _notificationService.SendNotificationAsync(userId, new SendNotificationRequest
            {
                UserId = leave.ManagerId.Value,
                Title = "Leave Request Cancelled",
                Message = $"{leave.User.FullName} cancelled leave request #{leave.LeaveId}."
            });
        }

        return MapLeaveResponse(leave);
    }

    public async Task<List<LeaveBalanceResponse>> GetCurrentLeaveBalanceAsync(int userId)
    {
        _logger.LogInformation("Fetching leave balance for UserId {UserId}", userId);

        await EnsureBalancesExistAsync(userId);

        return await _context.LeaveBalances
            .Include(x => x.User)
            .Where(x => x.UserId == userId)
            .Join(_context.LeavePolicies,
                balance => balance.LeaveType,
                policy => policy.LeaveType,
                (balance, policy) => new LeaveBalanceResponse
                {
                    UserId = balance.UserId,
                    EmployeeName = balance.User.FullName,
                    LeaveType = balance.LeaveType,
                    LeaveTypeName = policy.LeaveTypeName,
                    TotalCredited = balance.TotalCredited,
                    Used = balance.Used,
                    AvailableBalance = balance.AvailableBalance,
                    UpdatedDate = balance.UpdatedDate.HasValue ? balance.UpdatedDate.Value.ToLocalTime().ToString("dd-MM-yyyy hh:mm tt") : null
                })
            .OrderBy(x => x.LeaveType)
            .ToListAsync();
    }

    public async Task<List<LeaveHistoryResponse>> GetPendingRequestsForTeamAsync(int managerOrAdminId, string role)
    {
        var query = _context.LeaveRequests
            .Include(x => x.User)
            .Include(x => x.Manager)
            .Where(x => x.Status == "Pending" || x.Status.StartsWith("Pending Level") || x.Status == "Partially Approved");

        if (role == "Manager")
        {
            var assignedLeaveIds = _context.LeaveApprovalSteps
                .Where(step => step.ApproverUserId == managerOrAdminId && step.Status == "Pending")
                .Select(step => step.LeaveId);

            query = query.Where(x => x.User.ManagerId == managerOrAdminId || assignedLeaveIds.Contains(x.LeaveId));
        }
        else if (role != "Admin")
        {
            throw new UnauthorizedAccessException("Only Admin or Manager can view pending team requests.");
        }

        var leaves = await query
            .OrderBy(x => x.CreatedDate)
            .ToListAsync();

        return leaves.Select(MapLeaveResponse).ToList();
    }

    public async Task<LeaveHistoryResponse> ApproveLeaveAsync(int leaveId, int approvedBy, string approverRole, LeaveDecisionRequest request)
    {
        _logger.LogInformation("Approve leave request started. LeaveId {LeaveId}, ApprovedBy {ApprovedBy}, Role {Role}", leaveId, approvedBy, approverRole);

        var leave = await GetPendingLeaveForDecisionAsync(leaveId, approvedBy, approverRole);
        var policy = await GetActivePolicyAsync(leave.LeaveType);

        var hasWorkflowSteps = await _context.LeaveApprovalSteps.AnyAsync(x => x.LeaveId == leaveId);
        if (_workflowEngineService != null && hasWorkflowSteps)
        {
            var finalApproval = await _workflowEngineService.ProcessApprovalAsync(leaveId, approvedBy, request.ManagerRemarks ?? string.Empty);
            leave = await _context.LeaveRequests.Include(x => x.User).Include(x => x.Manager).FirstAsync(x => x.LeaveId == leaveId);

            if (!finalApproval)
            {
                if (_auditService != null)
                {
                    await _auditService.LogAsync(new AuditCreateRequest
                {
                    UserId = approvedBy,
                    ModuleName = "Leave",
                    ActionName = "Partially Approved",
                    EntityName = nameof(LeaveRequest),
                    EntityId = leave.LeaveId.ToString(),
                    UpdatedValues = new { leave.Status, request.ManagerRemarks }
                    });
                }

                return MapLeaveResponse(leave);
            }
        }
        else
        {
            leave.Status = "Approved";
            leave.ApprovedBy = approvedBy;
            leave.ApprovedDate = DateTime.UtcNow;
            leave.ManagerRemarks = request.ManagerRemarks;
        }

        await ValidateBalanceAsync(leave.UserId, leave.LeaveType, leave.TotalDays);

        var balance = await _context.LeaveBalances.FirstAsync(x => x.UserId == leave.UserId && x.LeaveType == leave.LeaveType);
        balance.Used += leave.TotalDays;
        balance.AvailableBalance -= leave.TotalDays;
        balance.UpdatedDate = DateTime.UtcNow;

        leave.Status = "Approved";
        leave.ApprovedBy = approvedBy;
        leave.ApprovedDate = DateTime.UtcNow;
        leave.ManagerRemarks = request.ManagerRemarks;

        _context.LeaveBalanceTransactions.Add(new LeaveBalanceTransaction
        {
            UserId = leave.UserId,
            LeaveType = leave.LeaveType,
            TransactionType = "Debit",
            Days = leave.TotalDays,
            LeaveId = leave.LeaveId,
            Remarks = "Leave balance deducted after final approval",
            CreatedDate = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();

        if (_auditService != null)
        {
            await _auditService.LogAsync(new AuditCreateRequest
            {
                UserId = approvedBy,
                ModuleName = "Leave",
                ActionName = "Approved",
                EntityName = nameof(LeaveRequest),
                EntityId = leave.LeaveId.ToString(),
                UpdatedValues = new { leave.Status, leave.ApprovedBy, leave.ApprovedDate, leave.ManagerRemarks }
            });
        }

        _logger.LogInformation("Leave approved successfully. LeaveId {LeaveId}, ApprovedBy {ApprovedBy}, DeductedDays {Days}", leave.LeaveId, approvedBy, leave.TotalDays);

        await _notificationService.SendNotificationAsync(approvedBy, new SendNotificationRequest
        {
            UserId = leave.UserId,
            Title = "Leave Request Approved",
            Message = $"Your {policy.LeaveTypeName} request #{leave.LeaveId} has been approved. Remarks: {request.ManagerRemarks ?? "No remarks"}"
        });

        return MapLeaveResponse(leave);
    }

    public async Task<LeaveHistoryResponse> RejectLeaveAsync(int leaveId, int rejectedBy, string approverRole, LeaveDecisionRequest request)
    {
        _logger.LogInformation("Reject leave request started. LeaveId {LeaveId}, RejectedBy {RejectedBy}, Role {Role}", leaveId, rejectedBy, approverRole);
        var leave = await GetPendingLeaveForDecisionAsync(leaveId, rejectedBy, approverRole);
        var policy = await GetActivePolicyAsync(leave.LeaveType);

        var hasWorkflowSteps = await _context.LeaveApprovalSteps.AnyAsync(x => x.LeaveId == leaveId);
        if (_workflowEngineService != null && hasWorkflowSteps)
        {
            await _workflowEngineService.RejectAsync(leaveId, rejectedBy, request.ManagerRemarks ?? string.Empty);
            leave = await _context.LeaveRequests.Include(x => x.User).Include(x => x.Manager).FirstAsync(x => x.LeaveId == leaveId);
        }
        else
        {
            leave.Status = "Rejected";
            leave.ApprovedBy = rejectedBy;
            leave.ApprovedDate = DateTime.UtcNow;
            leave.ManagerRemarks = request.ManagerRemarks;
            await _context.SaveChangesAsync();
        }

        if (_auditService != null)
        {
            await _auditService.LogAsync(new AuditCreateRequest
            {
                UserId = rejectedBy,
                ModuleName = "Leave",
                ActionName = "Rejected",
                EntityName = nameof(LeaveRequest),
                EntityId = leave.LeaveId.ToString(),
                UpdatedValues = new { leave.Status, leave.ApprovedBy, leave.ApprovedDate, leave.ManagerRemarks }
            });
        }

        _logger.LogInformation("Leave rejected successfully. LeaveId {LeaveId}, RejectedBy {RejectedBy}", leave.LeaveId, rejectedBy);

        await _notificationService.SendNotificationAsync(rejectedBy, new SendNotificationRequest
        {
            UserId = leave.UserId,
            Title = "Leave Request Rejected",
            Message = $"Your {policy.LeaveTypeName} request #{leave.LeaveId} has been rejected. Remarks: {request.ManagerRemarks ?? "No remarks"}"
        });

        return MapLeaveResponse(leave);
    }

    private async Task<LeaveRequest> GetPendingLeaveForDecisionAsync(int leaveId, int approverId, string approverRole)
    {
        var leave = await _context.LeaveRequests
            .Include(x => x.User)
            .Include(x => x.Manager)
            .FirstOrDefaultAsync(x => x.LeaveId == leaveId)
            ?? throw new KeyNotFoundException("Leave request not found.");

        if (!(leave.Status == "Pending" || leave.Status.StartsWith("Pending Level") || leave.Status == "Partially Approved"))
        {
            throw new InvalidOperationException("Only pending leave requests can be approved or rejected.");
        }

        if (approverRole == "Manager" && leave.User.ManagerId != approverId)
        {
            var assignedByWorkflow = await _context.LeaveApprovalSteps
                .AnyAsync(x => x.LeaveId == leaveId && x.ApproverUserId == approverId && x.Status == "Pending");

            if (!assignedByWorkflow)
            {
                throw new UnauthorizedAccessException("Manager can approve/reject only assigned or delegated leave requests.");
            }
        }

        if (approverRole != "Manager" && approverRole != "Admin")
        {
            throw new UnauthorizedAccessException("Only Admin or Manager can approve/reject leave requests.");
        }

        return leave;
    }

    private async Task ValidateNoOverlapAsync(int userId, DateTime fromDate, DateTime toDate)
    {
        var hasOverlap = await _context.LeaveRequests.AnyAsync(x =>
            x.UserId == userId &&
            (x.Status == "Pending" || x.Status == "Approved") &&
            x.FromDate <= toDate && fromDate <= x.ToDate);

        if (hasOverlap)
        {
            throw new InvalidOperationException("Overlapping pending or approved leave request already exists for this date range.");
        }
    }

    private async Task ValidateBalanceAsync(int userId, string leaveType, decimal requestedDays)
    {
        await EnsureBalancesExistAsync(userId);

        var balance = await _context.LeaveBalances.FirstOrDefaultAsync(x => x.UserId == userId && x.LeaveType == leaveType)
            ?? throw new InvalidOperationException("Leave balance not found for selected leave type.");

        if (balance.AvailableBalance < requestedDays)
        {
            _logger.LogWarning(
                "Insufficient leave balance. UserId {UserId}, LeaveType {LeaveType}, Available {Available}, Requested {Requested}",
                userId,
                leaveType,
                balance.AvailableBalance,
                requestedDays);

            throw new InvalidOperationException($"Insufficient leave balance. Available: {balance.AvailableBalance}, Requested: {requestedDays}.");
        }
    }

    private async Task EnsureBalancesExistAsync(int userId)
    {
        var policies = await _context.LeavePolicies.Where(x => x.IsActive).ToListAsync();
        foreach (var policy in policies)
        {
            var exists = await _context.LeaveBalances.AnyAsync(x => x.UserId == userId && x.LeaveType == policy.LeaveType);
            if (!exists)
            {
                _context.LeaveBalances.Add(new LeaveBalance
                {
                    UserId = userId,
                    LeaveType = policy.LeaveType,
                    TotalCredited = policy.InitialBalance,
                    Used = 0,
                    AvailableBalance = policy.InitialBalance,
                    CreatedDate = DateTime.UtcNow
                });

                _context.LeaveBalanceTransactions.Add(new LeaveBalanceTransaction
                {
                    UserId = userId,
                    LeaveType = policy.LeaveType,
                    TransactionType = "Initial",
                    Days = policy.InitialBalance,
                    Remarks = "Initial annual leave balance",
                    CreatedDate = DateTime.UtcNow
                });
            }
        }
        await _context.SaveChangesAsync();
    }

    private static void ValidateDateRange(DateTime fromDate, DateTime toDate)
    {
        if (fromDate > toDate)
        {
            throw new InvalidOperationException("ToDate cannot be earlier than FromDate.");
        }

        if (fromDate < DateTime.Today)
        {
            throw new InvalidOperationException("Leave cannot be applied for past dates.");
        }
    }

    private static void ValidateMinimumNoticePeriod(LeavePolicy policy, DateTime fromDate)
    {
        var noticeDays = (fromDate - DateTime.Today).Days;
        if (noticeDays < policy.MinimumNoticeDays)
        {
            throw new InvalidOperationException($"{policy.LeaveTypeName} requires minimum {policy.MinimumNoticeDays} day(s) notice.");
        }
    }

    private static decimal CalculateWorkingDays(DateTime fromDate, DateTime toDate)
    {
        decimal days = 0;
        for (var date = fromDate.Date; date <= toDate.Date; date = date.AddDays(1))
        {
            if (date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday)
            {
                days++;
            }
        }
        return days;
    }

    private async Task<LeavePolicy> GetActivePolicyAsync(string leaveType)
    {
        var policy = await _context.LeavePolicies.FirstOrDefaultAsync(x => x.LeaveType == leaveType && x.IsActive);
        if (policy == null)
        {
            throw new InvalidOperationException("Invalid or inactive leave type.");
        }
        return policy;
    }

    private static LeaveHistoryResponse MapLeaveResponse(LeaveRequest leave)
    {
        return new LeaveHistoryResponse
        {
            LeaveId = leave.LeaveId,
            UserId = leave.UserId,
            EmployeeName = leave.User.FullName,
            ManagerId = leave.ManagerId,
            ManagerName = leave.Manager != null ? leave.Manager.FullName : null,
            LeaveType = leave.LeaveType,
            LeaveTypeName = leave.LeaveType switch
            {
                "CL" => "Casual Leave",
                "SL" => "Sick Leave",
                "EL" => "Earned Leave",
                _ => leave.LeaveType
            },
            FromDate = leave.FromDate.ToString("dd-MM-yyyy"),
            ToDate = leave.ToDate.ToString("dd-MM-yyyy"),
            TotalDays = leave.TotalDays,
            Reason = leave.Reason,
            Status = leave.Status,
            ManagerRemarks = leave.ManagerRemarks,
            CreatedDate = leave.CreatedDate.ToLocalTime().ToString("dd-MM-yyyy hh:mm tt"),
            ApprovedDate = leave.ApprovedDate.HasValue ? leave.ApprovedDate.Value.ToLocalTime().ToString("dd-MM-yyyy hh:mm tt") : null,
            CancelledDate = leave.CancelledDate.HasValue ? leave.CancelledDate.Value.ToLocalTime().ToString("dd-MM-yyyy hh:mm tt") : null
        };
    }
    private async Task NotifyAdminsIfPendingThresholdExceededAsync()
    {
        var pendingThreshold = _configuration?.GetValue<int>("NotificationSettings:PendingLeaveThreshold") ?? 10;

        var pendingCount = await _context.LeaveRequests
            .CountAsync(x => x.Status == "Pending");

        if (pendingCount <= pendingThreshold)
        {
            return;
        }

        var admins = await _context.Users
            .Where(x => x.Role == "Admin" && x.IsActive)
            .ToListAsync();

        foreach (var admin in admins)
        {
            await _notificationService.SendNotificationAsync(
                admin.UserId,
                new SendNotificationRequest
                {
                    UserId = admin.UserId,
                    Title = "High Pending Leave Requests",
                    Message = $"There are currently {pendingCount} pending leave requests."
                });
        }
    }
}
