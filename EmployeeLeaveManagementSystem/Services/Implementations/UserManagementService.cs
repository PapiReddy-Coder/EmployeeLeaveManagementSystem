using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class UserManagementService : IUserManagementService
{
    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly IAuditService? _auditService;
    private readonly IPasswordPolicyService? _passwordPolicy;

    public UserManagementService(ApplicationDbContext context, IMemoryCache cache, IPasswordPolicyService? passwordPolicy = null, IAuditService? auditService = null)
    {
        _context = context;
        _cache = cache;
        _auditService = auditService;
        _passwordPolicy = passwordPolicy;
    }

    public async Task<UserResponse> RegisterUserAsync(RegisterUserRequest request)
    {
        if (_passwordPolicy is not null) await _passwordPolicy.ValidateAsync(request.Password);
        var emailExists = await _context.Users.AnyAsync(x => x.Email == request.Email);
        if (emailExists)
        {
            throw new InvalidOperationException("Email already exists.");
        }

        if (request.ManagerId.HasValue)
        {
            await ValidateManagerAsync(request.ManagerId.Value);
        }

        var user = new User
        {
            FullName = request.FullName,
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = request.Role,
            ManagerId = request.ManagerId,
            IsActive = true,
            CreatedDate = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        await EnsureInitialLeaveBalancesAsync(user.UserId);

        if (_auditService != null)
        {
            await _auditService.LogAsync(new AuditCreateRequest
            {
                UserId = user.UserId,
                UserName = user.FullName,
                ModuleName = "User",
                ActionName = "Registered",
                EntityName = nameof(User),
                EntityId = user.UserId.ToString(),
                UpdatedValues = new { user.FullName, user.Email, user.Role, user.ManagerId }
            });
        }

        return await GetUserResponseAsync(user.UserId);
    }

    public async Task<UserResponse> UpdateOwnProfileAsync(int userId, UpdateProfileRequest request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(x => x.UserId == userId)
                   ?? throw new KeyNotFoundException("User not found.");

        var emailExists = await _context.Users.AnyAsync(x => x.Email == request.Email && x.UserId != userId);
        if (emailExists)
        {
            throw new InvalidOperationException("Email already exists.");
        }

        user.FullName = request.FullName;
        user.Email = request.Email;
        user.UpdatedDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return await GetUserResponseAsync(user.UserId);
    }

    public async Task<UserResponse> AssignRoleAsync(int userId, AssignRoleRequest request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(x => x.UserId == userId)
                   ?? throw new KeyNotFoundException("User not found.");

        var previousRole = user.Role;
        user.Role = request.Role;
        user.UpdatedDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _cache.Remove($"user_role_{userId}");

        await EnsureInitialLeaveBalancesAsync(user.UserId);

        if (_auditService != null)
        {
            await _auditService.LogAsync(new AuditCreateRequest
            {
                UserId = user.UserId,
                UserName = user.FullName,
                ModuleName = "User",
                ActionName = "Role Assigned",
                EntityName = nameof(User),
                EntityId = user.UserId.ToString(),
                PreviousValues = new { Role = previousRole },
                UpdatedValues = new { user.Role }
            });
        }

        return await GetUserResponseAsync(user.UserId);
    }

    public async Task<UserResponse> AssignManagerAsync(int userId, AssignManagerRequest request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(x => x.UserId == userId)
                   ?? throw new KeyNotFoundException("User not found.");

        if (user.UserId == request.ManagerId)
        {
            throw new InvalidOperationException("User cannot be assigned as their own manager.");
        }

        await ValidateManagerAsync(request.ManagerId);

        user.ManagerId = request.ManagerId;
        user.UpdatedDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return await GetUserResponseAsync(user.UserId);
    }

    public async Task<UserResponse> UpdateStatusAsync(int userId, UpdateUserStatusRequest request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(x => x.UserId == userId)
                   ?? throw new KeyNotFoundException("User not found.");

        var previousStatus = user.IsActive;
        user.IsActive = request.IsActive;
        user.UpdatedDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _cache.Remove($"user_role_{userId}");

        if (_auditService != null)
        {
            await _auditService.LogAsync(new AuditCreateRequest
            {
                UserId = user.UserId,
                UserName = user.FullName,
                ModuleName = "User",
                ActionName = "Status Updated",
                EntityName = nameof(User),
                EntityId = user.UserId.ToString(),
                PreviousValues = new { IsActive = previousStatus },
                UpdatedValues = new { user.IsActive }
            });
        }

        return await GetUserResponseAsync(user.UserId);
    }

    public async Task<string> GetUserRoleAsync(int userId)
    {
        var cacheKey = $"user_role_{userId}";

        if (_cache.TryGetValue(cacheKey, out string? role) && role != null)
        {
            return role;
        }

        var user = await _context.Users.FindAsync(userId);

        if (user == null)
        {
            throw new KeyNotFoundException("User not found.");
        }

        _cache.Set(cacheKey, user.Role, TimeSpan.FromMinutes(30));

        return user.Role;
    }

    private async Task ValidateManagerAsync(int managerId)
    {
        var manager = await _context.Users.FirstOrDefaultAsync(x => x.UserId == managerId && x.Role == "Manager" && x.IsActive);
        if (manager == null)
        {
            throw new InvalidOperationException("ManagerId must reference an active user with Manager role.");
        }
    }

    private async Task EnsureInitialLeaveBalancesAsync(int userId)
    {
        var policies = await _context.LeavePolicies.Where(x => x.IsActive).ToListAsync();
        if (!policies.Any())
        {
            policies = new List<LeavePolicy>
            {
                new LeavePolicy { LeaveType = "CL", LeaveTypeName = "Casual Leave", InitialBalance = 12, MonthlyAccrual = 1, MinimumNoticeDays = 1, IsActive = true },
                new LeavePolicy { LeaveType = "SL", LeaveTypeName = "Sick Leave", InitialBalance = 8, MonthlyAccrual = 0.5m, MinimumNoticeDays = 0, IsActive = true },
                new LeavePolicy { LeaveType = "EL", LeaveTypeName = "Earned Leave", InitialBalance = 15, MonthlyAccrual = 1.25m, MinimumNoticeDays = 7, IsActive = true }
            };
            _context.LeavePolicies.AddRange(policies);
            await _context.SaveChangesAsync();
        }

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

    private async Task<UserResponse> GetUserResponseAsync(int userId)
    {
        return await _context.Users
            .Include(x => x.Manager)
            .Where(x => x.UserId == userId)
            .Select(x => new UserResponse
            {
                UserId = x.UserId,
                FullName = x.FullName,
                Email = x.Email,
                Role = x.Role,
                IsActive = x.IsActive,
                ManagerId = x.ManagerId,
                ManagerName = x.Manager != null ? x.Manager.FullName : null,
                CreatedDate = x.CreatedDate.ToLocalTime().ToString("dd-MM-yyyy hh:mm tt"),
                UpdatedDate = x.UpdatedDate.HasValue ? x.UpdatedDate.Value.ToLocalTime().ToString("dd-MM-yyyy hh:mm tt") : null
            })
            .FirstAsync();
    }
}
