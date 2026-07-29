using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class ApprovalDelegationService : IApprovalDelegationService
{
    private readonly ApplicationDbContext _context;
    private readonly IAuditService _auditService;
    private readonly ILogger<ApprovalDelegationService> _logger;

    public ApprovalDelegationService(ApplicationDbContext context, IAuditService auditService, ILogger<ApprovalDelegationService> logger)
    {
        _context = context;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<DelegationResponse> CreateDelegationAsync(CreateDelegationRequest request, int currentUserId, string currentUserRole)
    {
        var fromManagerId = request.FromManagerId ?? currentUserId;

        if (currentUserRole == "Manager" && fromManagerId != currentUserId)
        {
            throw new UnauthorizedAccessException("Manager can create delegation only for self.");
        }

        if (currentUserRole != "Admin" && currentUserRole != "Manager")
        {
            throw new UnauthorizedAccessException("Only Admin or Manager can create approval delegation.");
        }

        if (fromManagerId == request.ToManagerId)
        {
            throw new InvalidOperationException("Manager cannot delegate approval to self.");
        }

        if (request.StartDate.Date > request.EndDate.Date)
        {
            throw new InvalidOperationException("Delegation end date cannot be before start date.");
        }

        var fromManager = await GetActiveManagerAsync(fromManagerId);
        var toManager = await GetActiveManagerAsync(request.ToManagerId);

        await EnsureNoCircularDelegationAsync(fromManagerId, request.ToManagerId);

        var overlaps = await _context.ApprovalDelegations.AnyAsync(x =>
            x.FromManagerId == fromManagerId &&
            x.Status != "Expired" && x.Status != "Revoked" &&
            x.StartDate.Date <= request.EndDate.Date && request.StartDate.Date <= x.EndDate.Date);

        if (overlaps)
        {
            throw new InvalidOperationException("An active or scheduled delegation already exists for the selected date range.");
        }

        var delegation = new ApprovalDelegation
        {
            FromManagerId = fromManagerId,
            ToManagerId = request.ToManagerId,
            StartDate = request.StartDate.Date,
            EndDate = request.EndDate.Date,
            Status = IsActiveWindow(request.StartDate.Date, request.EndDate.Date) ? "Active" : "Scheduled",
            Reason = request.Reason,
            CreatedBy = currentUserId,
            CreatedDate = DateTime.UtcNow
        };

        _context.ApprovalDelegations.Add(delegation);
        await _context.SaveChangesAsync();

        _context.DelegationHistories.Add(new DelegationHistory
        {
            ApprovalDelegationId = delegation.ApprovalDelegationId,
            Action = "Created",
            PerformedBy = currentUserId,
            Remarks = request.Reason
        });
        await _context.SaveChangesAsync();

        if (delegation.Status == "Active")
        {
            await ReassignPendingApprovalStepsAsync(delegation);
        }

        await _auditService.LogAsync(new AuditCreateRequest
        {
            UserId = currentUserId,
            ModuleName = "Delegation",
            ActionName = "Created",
            EntityName = nameof(ApprovalDelegation),
            EntityId = delegation.ApprovalDelegationId.ToString(),
            UpdatedValues = new { delegation.FromManagerId, delegation.ToManagerId, delegation.StartDate, delegation.EndDate, delegation.Status }
        });

        _logger.LogInformation("Delegation created. From {FromManagerId} to {ToManagerId}", fromManagerId, request.ToManagerId);
        return Map(delegation, fromManager.FullName, toManager.FullName);
    }

    public async Task RevokeDelegationAsync(int delegationId, int currentUserId, string currentUserRole)
    {
        var delegation = await _context.ApprovalDelegations.FirstOrDefaultAsync(x => x.ApprovalDelegationId == delegationId)
            ?? throw new KeyNotFoundException("Delegation not found.");

        if (currentUserRole == "Manager" && delegation.FromManagerId != currentUserId)
        {
            throw new UnauthorizedAccessException("Manager can revoke only own delegation.");
        }

        if (currentUserRole != "Admin" && currentUserRole != "Manager")
        {
            throw new UnauthorizedAccessException("Only Admin or Manager can revoke delegation.");
        }

        var previous = new { delegation.Status };
        delegation.Status = "Revoked";
        delegation.UpdatedDate = DateTime.UtcNow;

        _context.DelegationHistories.Add(new DelegationHistory
        {
            ApprovalDelegationId = delegation.ApprovalDelegationId,
            Action = "Revoked",
            PerformedBy = currentUserId
        });

        await _context.SaveChangesAsync();

        await _auditService.LogAsync(new AuditCreateRequest
        {
            UserId = currentUserId,
            ModuleName = "Delegation",
            ActionName = "Revoked",
            EntityName = nameof(ApprovalDelegation),
            EntityId = delegation.ApprovalDelegationId.ToString(),
            PreviousValues = previous,
            UpdatedValues = new { delegation.Status }
        });
    }

    public async Task<List<DelegationResponse>> GetDelegationsAsync()
    {
        return await _context.ApprovalDelegations
            .Include(x => x.FromManager)
            .Include(x => x.ToManager)
            .OrderByDescending(x => x.CreatedDate)
            .Select(x => new DelegationResponse
            {
                ApprovalDelegationId = x.ApprovalDelegationId,
                FromManagerId = x.FromManagerId,
                FromManagerName = x.FromManager.FullName,
                ToManagerId = x.ToManagerId,
                ToManagerName = x.ToManager.FullName,
                StartDate = x.StartDate.ToString("dd-MM-yyyy"),
                EndDate = x.EndDate.ToString("dd-MM-yyyy"),
                Status = x.Status,
                Reason = x.Reason
            })
            .ToListAsync();
    }

    public async Task ActivateAndExpireDelegationsAsync(CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow.Date;
        var delegations = await _context.ApprovalDelegations
            .Where(x => x.Status == "Scheduled" || x.Status == "Active")
            .ToListAsync(cancellationToken);

        foreach (var delegation in delegations)
        {
            if (delegation.Status == "Scheduled" && delegation.StartDate.Date <= today && delegation.EndDate.Date >= today)
            {
                delegation.Status = "Active";
                delegation.UpdatedDate = DateTime.UtcNow;
                _context.DelegationHistories.Add(new DelegationHistory { ApprovalDelegationId = delegation.ApprovalDelegationId, Action = "Activated", PerformedBy = delegation.CreatedBy });
                await ReassignPendingApprovalStepsAsync(delegation, cancellationToken);
            }
            else if (delegation.Status == "Active" && delegation.EndDate.Date < today)
            {
                delegation.Status = "Expired";
                delegation.UpdatedDate = DateTime.UtcNow;
                _context.DelegationHistories.Add(new DelegationHistory { ApprovalDelegationId = delegation.ApprovalDelegationId, Action = "Expired", PerformedBy = delegation.CreatedBy });
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<int?> ResolveActiveDelegateAsync(int managerId, DateTime onDate)
    {
        var delegation = await _context.ApprovalDelegations
            .Where(x => x.FromManagerId == managerId && x.Status == "Active" && x.StartDate.Date <= onDate.Date && x.EndDate.Date >= onDate.Date)
            .OrderByDescending(x => x.CreatedDate)
            .FirstOrDefaultAsync();

        return delegation?.ToManagerId;
    }

    private async Task<User> GetActiveManagerAsync(int userId)
    {
        return await _context.Users.FirstOrDefaultAsync(x => x.UserId == userId && x.IsActive && (x.Role == "Manager" || x.Role == "Admin"))
            ?? throw new InvalidOperationException("Selected approver must be an active Manager or Admin.");
    }

    private async Task EnsureNoCircularDelegationAsync(int fromManagerId, int toManagerId)
    {
        var visited = new HashSet<int> { fromManagerId };
        var current = toManagerId;

        while (true)
        {
            if (!visited.Add(current))
            {
                throw new InvalidOperationException("Circular delegation is not allowed.");
            }

            var next = await _context.ApprovalDelegations
                .Where(x => x.FromManagerId == current && x.Status != "Expired" && x.Status != "Revoked")
                .OrderByDescending(x => x.CreatedDate)
                .Select(x => (int?)x.ToManagerId)
                .FirstOrDefaultAsync();

            if (!next.HasValue)
            {
                break;
            }

            current = next.Value;
        }
    }

    private async Task ReassignPendingApprovalStepsAsync(ApprovalDelegation delegation, CancellationToken cancellationToken = default)
    {
        var steps = await _context.LeaveApprovalSteps
            .Where(x => x.Status == "Pending" && x.ApproverUserId == delegation.FromManagerId)
            .ToListAsync(cancellationToken);

        foreach (var step in steps)
        {
            step.OriginalApproverUserId ??= delegation.FromManagerId;
            step.ApproverUserId = delegation.ToManagerId;
            step.DelegationId = delegation.ApprovalDelegationId;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private static bool IsActiveWindow(DateTime start, DateTime end)
    {
        var today = DateTime.UtcNow.Date;
        return start.Date <= today && end.Date >= today;
    }

    private static DelegationResponse Map(ApprovalDelegation delegation, string fromName, string toName) => new()
    {
        ApprovalDelegationId = delegation.ApprovalDelegationId,
        FromManagerId = delegation.FromManagerId,
        FromManagerName = fromName,
        ToManagerId = delegation.ToManagerId,
        ToManagerName = toName,
        StartDate = delegation.StartDate.ToString("dd-MM-yyyy"),
        EndDate = delegation.EndDate.ToString("dd-MM-yyyy"),
        Status = delegation.Status,
        Reason = delegation.Reason
    };
}
