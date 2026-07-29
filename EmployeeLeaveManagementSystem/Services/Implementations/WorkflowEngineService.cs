using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class WorkflowEngineService : IWorkflowEngineService
{
    private readonly ApplicationDbContext _context;
    private readonly IApprovalDelegationService _delegationService;
    private readonly IAuditService _auditService;
    private readonly ILogger<WorkflowEngineService> _logger;
    private readonly IMemoryCache _cache;
    private static int _cacheVersion;

    public WorkflowEngineService(
        ApplicationDbContext context,
        IApprovalDelegationService delegationService,
        IAuditService auditService,
        ILogger<WorkflowEngineService> logger,
        IMemoryCache cache)
    {
        _context = context;
        _delegationService = delegationService;
        _auditService = auditService;
        _logger = logger;
        _cache = cache;
    }

    public async Task<WorkflowConfigurationResponse> CreateWorkflowAsync(CreateWorkflowConfigurationRequest request)
    {
        ValidateWorkflowRequest(request);

        var workflow = new WorkflowConfiguration
        {
            WorkflowName = request.WorkflowName,
            ScopeType = request.ScopeType,
            DepartmentId = request.DepartmentId,
            LeaveType = string.IsNullOrWhiteSpace(request.LeaveType) ? null : request.LeaveType,
            IsActive = true,
            CreatedDate = DateTime.UtcNow,
            Steps = request.Steps
                .OrderBy(x => x.LevelNumber)
                .Select(x => new WorkflowStep
                {
                    LevelNumber = x.LevelNumber,
                    ApproverType = x.ApproverType,
                    ApproverRole = x.ApproverRole,
                    ApproverUserId = x.ApproverUserId,
                    IsActive = true
                })
                .ToList()
        };

        _context.WorkflowConfigurations.Add(workflow);
        await _context.SaveChangesAsync();
        RemoveWorkflowCache();

        await _auditService.LogAsync(new AuditCreateRequest
        {
            ModuleName = "Workflow",
            ActionName = "Created",
            EntityName = nameof(WorkflowConfiguration),
            EntityId = workflow.WorkflowConfigurationId.ToString(),
            UpdatedValues = request
        });

        return await MapAsync(workflow.WorkflowConfigurationId);
    }

    public async Task<WorkflowConfigurationResponse> UpdateWorkflowAsync(int id, CreateWorkflowConfigurationRequest request)
    {
        ValidateWorkflowRequest(request);
        var workflow = await _context.WorkflowConfigurations
            .Include(x => x.Steps)
            .FirstOrDefaultAsync(x => x.WorkflowConfigurationId == id)
            ?? throw new KeyNotFoundException("Workflow configuration not found.");

        var previous = new
        {
            workflow.WorkflowName,
            workflow.ScopeType,
            workflow.DepartmentId,
            workflow.LeaveType,
            Steps = workflow.Steps.Select(x => new { x.LevelNumber, x.ApproverType, x.ApproverRole, x.ApproverUserId }).ToList()
        };

        workflow.WorkflowName = request.WorkflowName;
        workflow.ScopeType = request.ScopeType;
        workflow.DepartmentId = request.DepartmentId;
        workflow.LeaveType = string.IsNullOrWhiteSpace(request.LeaveType) ? null : request.LeaveType;
        workflow.UpdatedDate = DateTime.UtcNow;

        _context.WorkflowSteps.RemoveRange(workflow.Steps);
        workflow.Steps = request.Steps
            .OrderBy(x => x.LevelNumber)
            .Select(x => new WorkflowStep
            {
                WorkflowConfigurationId = workflow.WorkflowConfigurationId,
                LevelNumber = x.LevelNumber,
                ApproverType = x.ApproverType,
                ApproverRole = x.ApproverRole,
                ApproverUserId = x.ApproverUserId,
                IsActive = true
            })
            .ToList();

        await _context.SaveChangesAsync();
        RemoveWorkflowCache();

        await _auditService.LogAsync(new AuditCreateRequest
        {
            ModuleName = "Workflow",
            ActionName = "Updated",
            EntityName = nameof(WorkflowConfiguration),
            EntityId = workflow.WorkflowConfigurationId.ToString(),
            PreviousValues = previous,
            UpdatedValues = request
        });

        return await MapAsync(workflow.WorkflowConfigurationId);
    }

    public async Task DeleteWorkflowAsync(int id)
    {
        var workflow = await _context.WorkflowConfigurations.FirstOrDefaultAsync(x => x.WorkflowConfigurationId == id)
            ?? throw new KeyNotFoundException("Workflow configuration not found.");

        var previous = new { workflow.IsActive };
        workflow.IsActive = false;
        workflow.UpdatedDate = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        RemoveWorkflowCache();

        await _auditService.LogAsync(new AuditCreateRequest
        {
            ModuleName = "Workflow",
            ActionName = "Deleted",
            EntityName = nameof(WorkflowConfiguration),
            EntityId = workflow.WorkflowConfigurationId.ToString(),
            PreviousValues = previous,
            UpdatedValues = new { workflow.IsActive }
        });
    }

    public async Task<WorkflowConfiguration?> GetActiveWorkflowEntityAsync(int? departmentId, string leaveType)
    {
        // Priority: Department + LeaveType, Department + All, Organization + LeaveType, Organization + All
        var query = _context.WorkflowConfigurations
            .Include(x => x.Steps.Where(s => s.IsActive))
            .Where(x => x.IsActive);

        if (departmentId.HasValue)
        {
            var deptWorkflow = await query
                .Where(x => x.ScopeType == "Department" && x.DepartmentId == departmentId.Value && (x.LeaveType == leaveType || x.LeaveType == null))
                .OrderByDescending(x => x.LeaveType == leaveType)
                .ThenByDescending(x => x.CreatedDate)
                .FirstOrDefaultAsync();

            if (deptWorkflow != null)
            {
                return deptWorkflow;
            }
        }

        return await query
            .Where(x => x.ScopeType == "Organization" && (x.LeaveType == leaveType || x.LeaveType == null))
            .OrderByDescending(x => x.LeaveType == leaveType)
            .ThenByDescending(x => x.CreatedDate)
            .FirstOrDefaultAsync();
    }

    public async Task<WorkflowConfigurationResponse?> GetActiveWorkflowAsync(
        int? departmentId,
        string leaveType)
    {
        if (string.IsNullOrWhiteSpace(leaveType))
        {
            throw new InvalidOperationException("Leave type is required.");
        }

        var normalizedLeaveType = leaveType.Trim().ToUpperInvariant();

        var cacheKey =
            $"master:workflow:v{Volatile.Read(ref _cacheVersion)}:" +
            $"{departmentId?.ToString() ?? "org"}:" +
            $"{normalizedLeaveType}";

        if (_cache.TryGetValue<WorkflowConfigurationResponse>(
                cacheKey,
                out var cachedWorkflow)
            && cachedWorkflow is not null)
        {
            return cachedWorkflow;
        }

        var workflow = await GetActiveWorkflowEntityAsync(
            departmentId,
            normalizedLeaveType);

        if (workflow is null)
        {
            return null;
        }

        var result = await MapAsync(workflow.WorkflowConfigurationId);

        _cache.Set(
            cacheKey,
            result,
            TimeSpan.FromMinutes(10));

        return result;
    }

    public async Task<List<LeaveApprovalStep>> CreateApprovalStepsAsync(LeaveRequest leaveRequest)
    {
        var workflow = await GetActiveWorkflowEntityAsync(leaveRequest.User.DepartmentId, leaveRequest.LeaveType);
        if (workflow == null || !workflow.Steps.Any())
        {
            return new List<LeaveApprovalStep>();
        }

        var steps = new List<LeaveApprovalStep>();
        foreach (var workflowStep in workflow.Steps.OrderBy(x => x.LevelNumber))
        {
            var approverId = await ResolveApproverAsync(leaveRequest, workflowStep);
            var delegatedApproverId = await _delegationService.ResolveActiveDelegateAsync(approverId, DateTime.UtcNow);

            steps.Add(new LeaveApprovalStep
            {
                LeaveId = leaveRequest.LeaveId,
                LevelNumber = workflowStep.LevelNumber,
                ApproverUserId = delegatedApproverId ?? approverId,
                OriginalApproverUserId = delegatedApproverId.HasValue ? approverId : null,
                Status = workflowStep.LevelNumber == workflow.Steps.Min(x => x.LevelNumber) ? "Pending" : "Waiting",
                CreatedDate = DateTime.UtcNow
            });
        }

        _context.LeaveApprovalSteps.AddRange(steps);
        leaveRequest.Status = $"Pending Level {steps.Min(x => x.LevelNumber)} Approval";
        await _context.SaveChangesAsync();

        await _auditService.LogAsync(new AuditCreateRequest
        {
            UserId = leaveRequest.UserId,
            ModuleName = "Workflow",
            ActionName = "Approval Steps Created",
            EntityName = nameof(LeaveRequest),
            EntityId = leaveRequest.LeaveId.ToString(),
            UpdatedValues = steps.Select(x => new { x.LevelNumber, x.ApproverUserId, x.Status }).ToList()
        });

        return steps;
    }

    public async Task<bool> ProcessApprovalAsync(int leaveId, int approverId, string remarks)
    {
        var steps = await _context.LeaveApprovalSteps
            .Where(x => x.LeaveId == leaveId)
            .OrderBy(x => x.LevelNumber)
            .ToListAsync();

        if (!steps.Any())
        {
            return true;
        }

        var current = steps.FirstOrDefault(x => x.Status == "Pending")
            ?? throw new InvalidOperationException("No pending approval step found for this leave request.");

        if (current.ApproverUserId != approverId)
        {
            throw new UnauthorizedAccessException("This approval step is not assigned to the logged-in approver.");
        }

        current.Status = "Approved";
        current.ActionDate = DateTime.UtcNow;
        current.Remarks = remarks;

        var next = steps.FirstOrDefault(x => x.LevelNumber > current.LevelNumber && x.Status == "Waiting");
        var leave = await _context.LeaveRequests.FirstAsync(x => x.LeaveId == leaveId);

        if (next != null)
        {
            next.Status = "Pending";
            leave.Status = $"Pending Level {next.LevelNumber} Approval";
            await _context.SaveChangesAsync();
            return false;
        }

        leave.Status = "Approved";
        leave.ApprovedBy = approverId;
        leave.ApprovedDate = DateTime.UtcNow;
        leave.ManagerRemarks = remarks;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task RejectAsync(int leaveId, int approverId, string remarks)
    {
        var current = await _context.LeaveApprovalSteps
            .FirstOrDefaultAsync(x => x.LeaveId == leaveId && x.Status == "Pending")
            ?? throw new InvalidOperationException("No pending approval step found for this leave request.");

        if (current.ApproverUserId != approverId)
        {
            throw new UnauthorizedAccessException("This approval step is not assigned to the logged-in approver.");
        }

        current.Status = "Rejected";
        current.ActionDate = DateTime.UtcNow;
        current.Remarks = remarks;

        var leave = await _context.LeaveRequests.FirstAsync(x => x.LeaveId == leaveId);
        leave.Status = "Rejected";
        leave.ApprovedBy = approverId;
        leave.ApprovedDate = DateTime.UtcNow;
        leave.ManagerRemarks = remarks;
        await _context.SaveChangesAsync();
    }

    public async Task<WorkflowProgressResponse> GetProgressAsync(int leaveId)
    {
        var leave = await _context.LeaveRequests.FirstOrDefaultAsync(x => x.LeaveId == leaveId)
            ?? throw new KeyNotFoundException("Leave request not found.");

        var steps = await _context.LeaveApprovalSteps
            .Include(x => x.ApproverUser)
            .Where(x => x.LeaveId == leaveId)
            .OrderBy(x => x.LevelNumber)
            .ToListAsync();

        return new WorkflowProgressResponse
        {
            LeaveId = leaveId,
            CurrentApprovalStage = steps.FirstOrDefault(x => x.Status == "Pending") is { } pending ? $"Level {pending.LevelNumber}" : leave.Status,
            CompletedApprovers = steps.Where(x => x.Status == "Approved").Select(MapStep).ToList(),
            PendingApprovers = steps.Where(x => x.Status == "Pending" || x.Status == "Waiting").Select(MapStep).ToList(),
            FinalStatus = leave.Status
        };
    }

    private async Task<int> ResolveApproverAsync(LeaveRequest leaveRequest, WorkflowStep step)
    {
        if (step.ApproverType == "User" && step.ApproverUserId.HasValue)
        {
            return step.ApproverUserId.Value;
        }

        if (step.ApproverType == "Role" && !string.IsNullOrWhiteSpace(step.ApproverRole))
        {
            var user = await _context.Users.FirstOrDefaultAsync(x => x.Role == step.ApproverRole && x.IsActive);
            if (user != null)
            {
                return user.UserId;
            }
        }

        if (leaveRequest.User.ManagerId.HasValue)
        {
            return leaveRequest.User.ManagerId.Value;
        }

        var admin = await _context.Users.FirstOrDefaultAsync(x => x.Role == "Admin" && x.IsActive)
            ?? throw new InvalidOperationException("No approver found for workflow step.");

        return admin.UserId;
    }

    private static ApprovalProgressStepResponse MapStep(LeaveApprovalStep step) => new()
    {
        LevelNumber = step.LevelNumber,
        ApproverUserId = step.ApproverUserId,
        ApproverName = step.ApproverUser.FullName,
        Status = step.Status,
        Remarks = step.Remarks,
        ActionDate = step.ActionDate?.ToLocalTime().ToString("dd-MM-yyyy hh:mm tt")
    };

    private async Task<WorkflowConfigurationResponse> MapAsync(int workflowConfigurationId)
    {
        var workflow = await _context.WorkflowConfigurations
            .Include(x => x.Steps)
            .ThenInclude(x => x.ApproverUser)
            .FirstAsync(x => x.WorkflowConfigurationId == workflowConfigurationId);

        return new WorkflowConfigurationResponse
        {
            WorkflowConfigurationId = workflow.WorkflowConfigurationId,
            WorkflowName = workflow.WorkflowName,
            ScopeType = workflow.ScopeType,
            DepartmentId = workflow.DepartmentId,
            LeaveType = workflow.LeaveType,
            IsActive = workflow.IsActive,
            Steps = workflow.Steps.OrderBy(x => x.LevelNumber).Select(x => new WorkflowStepResponse
            {
                WorkflowStepId = x.WorkflowStepId,
                LevelNumber = x.LevelNumber,
                ApproverType = x.ApproverType,
                ApproverRole = x.ApproverRole,
                ApproverUserId = x.ApproverUserId,
                ApproverName = x.ApproverUser?.FullName
            }).ToList()
        };
    }

    private static void ValidateWorkflowRequest(CreateWorkflowConfigurationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.WorkflowName))
        {
            throw new InvalidOperationException("Workflow name is required.");
        }

        if (request.Steps.Count == 0)
        {
            throw new InvalidOperationException("At least one workflow step is required.");
        }

        if (request.ScopeType == "Department" && !request.DepartmentId.HasValue)
        {
            throw new InvalidOperationException("DepartmentId is required for department workflow.");
        }

        if (request.Steps.Select(x => x.LevelNumber).Distinct().Count() != request.Steps.Count)
        {
            throw new InvalidOperationException("Workflow levels must be unique.");
        }
    }

    private static void RemoveWorkflowCache() => Interlocked.Increment(ref _cacheVersion);

}
