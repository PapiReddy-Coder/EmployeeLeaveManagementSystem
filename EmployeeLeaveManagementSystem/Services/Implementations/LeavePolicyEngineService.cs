using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class LeavePolicyEngineService : ILeavePolicyEngineService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<LeavePolicyEngineService> _logger;
    private readonly Microsoft.Extensions.Caching.Memory.IMemoryCache _cache;
    private static int _cacheVersion;
    private readonly ISystemConfigurationService? _systemConfiguration;

    public LeavePolicyEngineService(ApplicationDbContext context, ILogger<LeavePolicyEngineService> logger, Microsoft.Extensions.Caching.Memory.IMemoryCache cache, ISystemConfigurationService? systemConfiguration = null)
    {
        _context = context;
        _logger = logger;
        _cache = cache;
        _systemConfiguration = systemConfiguration;
    }

    public async Task<LeavePolicyConfigurationResponse> CreatePolicyAsync(CreateLeavePolicyConfigurationRequest request)
    {
        ValidatePolicyRequest(request.PolicyName, request.ScopeType, request.DepartmentId, request.Rules);

        var policy = new LeavePolicyConfiguration
        {
            PolicyName = request.PolicyName.Trim(),
            ScopeType = request.ScopeType,
            DepartmentId = request.ScopeType == "Department" ? request.DepartmentId : null,
            IsActive = true,
            CreatedDate = DateTime.UtcNow,
            Rules = request.Rules.Select(x => new LeavePolicyRule
            {
                LeaveType = x.LeaveType,
                LeaveTypeName = x.LeaveTypeName,
                MaxLeaveDaysPerYear = x.MaxLeaveDaysPerYear,
                MaxConsecutiveDaysPerRequest = x.MaxConsecutiveDaysPerRequest,
                MinimumNoticeDays = x.MinimumNoticeDays,
                CarryForwardAllowed = x.CarryForwardAllowed,
                CarryForwardCapDays = x.CarryForwardCapDays,
                IsActive = true
            }).ToList()
        };

        _context.LeavePolicyConfigurations.Add(policy);
        await _context.SaveChangesAsync();
        RemovePolicyCache();
        return await MapPolicyAsync(policy.LeavePolicyConfigurationId);
    }

    public async Task<LeavePolicyConfigurationResponse> UpdatePolicyAsync(int id, UpdateLeavePolicyConfigurationRequest request)
    {
        ValidatePolicyRequest(request.PolicyName, request.ScopeType, request.DepartmentId, request.Rules);

        var policy = await _context.LeavePolicyConfigurations
            .Include(x => x.Rules)
            .FirstOrDefaultAsync(x => x.LeavePolicyConfigurationId == id && x.IsActive)
            ?? throw new KeyNotFoundException("Leave policy configuration not found.");

        policy.PolicyName = request.PolicyName.Trim();
        policy.ScopeType = request.ScopeType;
        policy.DepartmentId = request.ScopeType == "Department" ? request.DepartmentId : null;
        policy.UpdatedDate = DateTime.UtcNow;

        foreach (var oldRule in policy.Rules)
        {
            oldRule.IsActive = false;
        }

        foreach (var rule in request.Rules)
        {
            policy.Rules.Add(new LeavePolicyRule
            {
                LeaveType = rule.LeaveType,
                LeaveTypeName = rule.LeaveTypeName,
                MaxLeaveDaysPerYear = rule.MaxLeaveDaysPerYear,
                MaxConsecutiveDaysPerRequest = rule.MaxConsecutiveDaysPerRequest,
                MinimumNoticeDays = rule.MinimumNoticeDays,
                CarryForwardAllowed = rule.CarryForwardAllowed,
                CarryForwardCapDays = rule.CarryForwardCapDays,
                IsActive = true
            });
        }

        await _context.SaveChangesAsync();
        RemovePolicyCache();
        return await MapPolicyAsync(id);
    }

    public async Task DeletePolicyAsync(int id)
    {
        var policy = await _context.LeavePolicyConfigurations
            .Include(x => x.Rules)
            .FirstOrDefaultAsync(x => x.LeavePolicyConfigurationId == id && x.IsActive)
            ?? throw new KeyNotFoundException("Leave policy configuration not found.");

        policy.IsActive = false;
        policy.UpdatedDate = DateTime.UtcNow;
        foreach (var rule in policy.Rules)
        {
            rule.IsActive = false;
        }

        await _context.SaveChangesAsync();
        RemovePolicyCache();
    }

    public async Task<EffectiveLeavePolicyResponse> GetActivePolicyAsync(
        int? departmentId,
        string leaveType)
    {
        if (string.IsNullOrWhiteSpace(leaveType))
        {
            throw new InvalidOperationException("Leave type is required.");
        }

        var normalizedLeaveType = leaveType.Trim().ToUpperInvariant();

        var cacheKey =
            $"master:policy:v{Volatile.Read(ref _cacheVersion)}:" +
            $"{departmentId?.ToString() ?? "org"}:" +
            $"{normalizedLeaveType}";

        if (_cache.TryGetValue<EffectiveLeavePolicyResponse>(
                cacheKey,
                out var cachedPolicy)
            && cachedPolicy is not null)
        {
            return cachedPolicy;
        }

        var orgRule = await _context.LeavePolicyRules
            .AsNoTracking()
            .Include(x => x.PolicyConfiguration)
            .Where(x =>
                x.IsActive &&
                x.LeaveType == normalizedLeaveType &&
                x.PolicyConfiguration.IsActive &&
                x.PolicyConfiguration.ScopeType == "Organization")
            .OrderByDescending(x =>
                x.PolicyConfiguration.CreatedDate)
            .FirstOrDefaultAsync();

        if (orgRule is null)
        {
            throw new InvalidOperationException(
                $"Organization-level active leave policy is missing " +
                $"for leave type {normalizedLeaveType}.");
        }

        LeavePolicyRule? departmentRule = null;

        if (departmentId.HasValue)
        {
            departmentRule = await _context.LeavePolicyRules
                .AsNoTracking()
                .Include(x => x.PolicyConfiguration)
                .Where(x =>
                    x.IsActive &&
                    x.LeaveType == normalizedLeaveType &&
                    x.PolicyConfiguration.IsActive &&
                    x.PolicyConfiguration.ScopeType == "Department" &&
                    x.PolicyConfiguration.DepartmentId ==
                        departmentId.Value)
                .OrderByDescending(x =>
                    x.PolicyConfiguration.CreatedDate)
                .FirstOrDefaultAsync();
        }

        var defaultMaximumDuration = _systemConfiguration is null ? 30 : await _systemConfiguration.GetValueAsync("leave.maximumrequestdurationdays", 30);
        var defaultNoticePeriod = _systemConfiguration is null ? 1 : await _systemConfiguration.GetValueAsync("leave.defaultnoticeperioddays", 1);

        var result = new EffectiveLeavePolicyResponse
        {
            ScopeUsed = departmentRule is not null
                ? "Department with organization fallback"
                : "Organization",

            DepartmentId = departmentId,

            LeaveType = normalizedLeaveType,

            LeaveTypeName =
                departmentRule?.LeaveTypeName ??
                orgRule.LeaveTypeName,

            MaxLeaveDaysPerYear =
                departmentRule?.MaxLeaveDaysPerYear ??
                orgRule.MaxLeaveDaysPerYear ??
                0,

            MaxConsecutiveDaysPerRequest =
                departmentRule?.MaxConsecutiveDaysPerRequest ??
                orgRule.MaxConsecutiveDaysPerRequest ??
                defaultMaximumDuration,

            MinimumNoticeDays =
                departmentRule?.MinimumNoticeDays ??
                orgRule.MinimumNoticeDays ??
                defaultNoticePeriod,

            CarryForwardAllowed =
                departmentRule?.CarryForwardAllowed ??
                orgRule.CarryForwardAllowed ??
                false,

            CarryForwardCapDays =
                departmentRule?.CarryForwardCapDays ??
                orgRule.CarryForwardCapDays ??
                0
        };

        _cache.Set(
            cacheKey,
            result,
            TimeSpan.FromMinutes(10));

        return result;
    }

    public async Task<LeavePolicyValidationResult> ValidateLeaveRequestAsync(int userId, string leaveType, DateTime fromDate, DateTime toDate)
    {
        if (fromDate.Date > toDate.Date)
        {
            return Invalid("ToDate cannot be earlier than FromDate.");
        }

        if (fromDate.Date < DateTime.Today)
        {
            return Invalid("Leave cannot be applied for past dates.");
        }

        var user = await _context.Users.FirstOrDefaultAsync(x => x.UserId == userId && x.IsActive)
            ?? throw new UnauthorizedAccessException("Active user not found.");

        var policy = await GetActivePolicyAsync(user.DepartmentId, leaveType);
        var totalDays = await CalculateHolidayAwareWorkingDaysAsync(user.DepartmentId, fromDate.Date, toDate.Date);

        if (totalDays <= 0)
        {
            return Invalid("Leave duration should contain at least one working day. Weekends and configured holidays are excluded.", totalDays, policy);
        }

        var noticeDays = (fromDate.Date - DateTime.Today).Days;
        if (noticeDays < policy.MinimumNoticeDays)
        {
            return Invalid($"{policy.LeaveTypeName} requires minimum {policy.MinimumNoticeDays} day(s) notice.", totalDays, policy);
        }

        if (policy.MaxConsecutiveDaysPerRequest > 0 && totalDays > policy.MaxConsecutiveDaysPerRequest)
        {
            return Invalid($"Leave request exceeds maximum consecutive days allowed by policy. Allowed: {policy.MaxConsecutiveDaysPerRequest}, Requested: {totalDays}.", totalDays, policy);
        }

        if (policy.MaxLeaveDaysPerYear > 0)
        {
            var yearStart = new DateTime(fromDate.Year, 1, 1);
            var nextYearStart = yearStart.AddYears(1);
            var alreadyRequested = await _context.LeaveRequests
                .Where(x => x.UserId == userId && x.LeaveType == leaveType &&
                            (x.Status == "Pending" || x.Status == "Approved") &&
                            x.FromDate >= yearStart && x.FromDate < nextYearStart)
                .SumAsync(x => (decimal?)x.TotalDays) ?? 0;

            if (alreadyRequested + totalDays > policy.MaxLeaveDaysPerYear)
            {
                return Invalid($"Leave request exceeds annual quota. Allowed: {policy.MaxLeaveDaysPerYear}, Already Used/Pending: {alreadyRequested}, Requested: {totalDays}.", totalDays, policy);
            }
        }

        return new LeavePolicyValidationResult
        {
            IsValid = true,
            Message = "Leave request satisfies active policy rules.",
            TotalWorkingDays = totalDays,
            EffectivePolicy = policy
        };
    }

    public async Task<decimal> CalculateHolidayAwareWorkingDaysAsync(int? departmentId, DateTime fromDate, DateTime toDate)
    {
        var holidayDates = await _context.HolidayCalendars
            .Where(x => x.IsActive && x.HolidayDate.Date >= fromDate.Date && x.HolidayDate.Date <= toDate.Date)
            .Where(x => x.ScopeType == "Global" ||
                        (x.ScopeType == "Department" && departmentId.HasValue && x.DepartmentId == departmentId.Value))
            .Select(x => x.HolidayDate.Date)
            .Distinct()
            .ToListAsync();

        decimal days = 0;
        for (var date = fromDate.Date; date <= toDate.Date; date = date.AddDays(1))
        {
            if (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday)
            {
                continue;
            }

            if (holidayDates.Contains(date.Date))
            {
                continue;
            }

            days++;
        }

        return days;
    }

    private static LeavePolicyValidationResult Invalid(string message, decimal totalDays = 0, EffectiveLeavePolicyResponse? policy = null)
    {
        return new LeavePolicyValidationResult
        {
            IsValid = false,
            Message = message,
            TotalWorkingDays = totalDays,
            EffectivePolicy = policy
        };
    }

    private static void ValidatePolicyRequest(string policyName, string scopeType, int? departmentId, List<LeavePolicyRuleRequest> rules)
    {
        if (string.IsNullOrWhiteSpace(policyName))
        {
            throw new InvalidOperationException("Policy name is required.");
        }

        if (scopeType != "Organization" && scopeType != "Department")
        {
            throw new InvalidOperationException("Policy scope must be Organization or Department.");
        }

        if (scopeType == "Department" && !departmentId.HasValue)
        {
            throw new InvalidOperationException("DepartmentId is required for department-level policy.");
        }

        if (rules == null || rules.Count == 0)
        {
            throw new InvalidOperationException("At least one leave policy rule is required.");
        }
    }

    private async Task<LeavePolicyConfigurationResponse> MapPolicyAsync(int id)
    {
        var policy = await _context.LeavePolicyConfigurations
            .Include(x => x.Department)
            .Include(x => x.Rules)
            .FirstAsync(x => x.LeavePolicyConfigurationId == id);

        return new LeavePolicyConfigurationResponse
        {
            LeavePolicyConfigurationId = policy.LeavePolicyConfigurationId,
            PolicyName = policy.PolicyName,
            ScopeType = policy.ScopeType,
            DepartmentId = policy.DepartmentId,
            DepartmentName = policy.Department?.DepartmentName,
            IsActive = policy.IsActive,
            Rules = policy.Rules.Where(x => x.IsActive).Select(x => new LeavePolicyRuleResponse
            {
                LeavePolicyRuleId = x.LeavePolicyRuleId,
                LeaveType = x.LeaveType,
                LeaveTypeName = x.LeaveTypeName,
                MaxLeaveDaysPerYear = x.MaxLeaveDaysPerYear,
                MaxConsecutiveDaysPerRequest = x.MaxConsecutiveDaysPerRequest,
                MinimumNoticeDays = x.MinimumNoticeDays,
                CarryForwardAllowed = x.CarryForwardAllowed,
                CarryForwardCapDays = x.CarryForwardCapDays,
                IsActive = x.IsActive
            }).ToList()
        };
    }

    private static void RemovePolicyCache() => Interlocked.Increment(ref _cacheVersion);

}
