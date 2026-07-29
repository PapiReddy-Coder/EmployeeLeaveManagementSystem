using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class LeaveAccrualService : ILeaveAccrualService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<LeaveAccrualService> _logger;

    public LeaveAccrualService(ApplicationDbContext context, ILogger<LeaveAccrualService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task RunMonthlyAccrualAsync(CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow;
        var year = today.Year;
        var month = today.Month;

        var activeUsers = await _context.Users
            .Where(x => x.IsActive && (x.Role == "Employee" || x.Role == "Manager" || x.Role == "Admin"))
            .ToListAsync(cancellationToken);

        var policies = await _context.LeavePolicies
            .Where(x => x.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var user in activeUsers)
        {
            foreach (var policy in policies)
            {
                var alreadyCredited = await _context.LeaveBalanceTransactions.AnyAsync(x =>
                    x.UserId == user.UserId &&
                    x.LeaveType == policy.LeaveType &&
                    x.TransactionType == "Accrual" &&
                    x.AccrualYear == year &&
                    x.AccrualMonth == month,
                    cancellationToken);

                if (alreadyCredited)
                {
                    continue;
                }

                var balance = await _context.LeaveBalances.FirstOrDefaultAsync(x =>
                    x.UserId == user.UserId && x.LeaveType == policy.LeaveType,
                    cancellationToken);

                if (balance == null)
                {
                    balance = new LeaveBalance
                    {
                        UserId = user.UserId,
                        LeaveType = policy.LeaveType,
                        TotalCredited = policy.InitialBalance,
                        Used = 0,
                        AvailableBalance = policy.InitialBalance,
                        CreatedDate = DateTime.UtcNow
                    };
                    _context.LeaveBalances.Add(balance);
                }

                balance.TotalCredited += policy.MonthlyAccrual;
                balance.AvailableBalance += policy.MonthlyAccrual;
                balance.UpdatedDate = DateTime.UtcNow;

                _context.LeaveBalanceTransactions.Add(new LeaveBalanceTransaction
                {
                    UserId = user.UserId,
                    LeaveType = policy.LeaveType,
                    TransactionType = "Accrual",
                    Days = policy.MonthlyAccrual,
                    AccrualYear = year,
                    AccrualMonth = month,
                    Remarks = "Monthly leave accrual",
                    CreatedDate = DateTime.UtcNow
                });
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Monthly leave accrual completed for {Month}/{Year}", month, year);
    }
}
