using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class CarryForwardService : ICarryForwardService
{
    private readonly ApplicationDbContext _context;
    private readonly ILeavePolicyEngineService _policyEngineService;
    private readonly ILogger<CarryForwardService> _logger;

    public CarryForwardService(ApplicationDbContext context, ILeavePolicyEngineService policyEngineService, ILogger<CarryForwardService> logger)
    {
        _context = context;
        _policyEngineService = policyEngineService;
        _logger = logger;
    }

    public async Task<CarryForwardResultResponse> ProcessCarryForwardAsync(int fromYear, int toYear, CancellationToken cancellationToken = default)
    {
        if (toYear <= fromYear)
        {
            throw new InvalidOperationException("ToYear must be greater than FromYear.");
        }

        var employees = await _context.Users
            .Where(x => x.IsActive && x.Role == "Employee")
            .ToListAsync(cancellationToken);

        var processedUsers = 0;
        var processedEntries = 0;
        decimal totalCarriedForward = 0;

        foreach (var employee in employees)
        {
            var balances = await _context.LeaveBalances
                .Where(x => x.UserId == employee.UserId)
                .ToListAsync(cancellationToken);

            var userProcessed = false;
            foreach (var balance in balances)
            {
                var policy = await _policyEngineService.GetActivePolicyAsync(employee.DepartmentId, balance.LeaveType);
                if (!policy.CarryForwardAllowed || policy.CarryForwardCapDays <= 0)
                {
                    continue;
                }

                var alreadyProcessed = await _context.CarryForwardHistories.AnyAsync(x =>
                    x.UserId == employee.UserId &&
                    x.LeaveType == balance.LeaveType &&
                    x.FromYear == fromYear &&
                    x.ToYear == toYear,
                    cancellationToken);

                if (alreadyProcessed)
                {
                    continue;
                }

                var unused = balance.AvailableBalance;
                var carryForwardDays = Math.Min(unused, policy.CarryForwardCapDays);
                if (carryForwardDays <= 0)
                {
                    continue;
                }

                balance.TotalCredited += carryForwardDays;
                balance.AvailableBalance += carryForwardDays;
                balance.UpdatedDate = DateTime.UtcNow;

                _context.CarryForwardHistories.Add(new CarryForwardHistory
                {
                    UserId = employee.UserId,
                    LeaveType = balance.LeaveType,
                    FromYear = fromYear,
                    ToYear = toYear,
                    UnusedDays = unused,
                    CarriedForwardDays = carryForwardDays,
                    ProcessedDate = DateTime.UtcNow,
                    Remarks = $"Carry-forward processed from {fromYear} to {toYear}."
                });

                _context.LeaveBalanceTransactions.Add(new LeaveBalanceTransaction
                {
                    UserId = employee.UserId,
                    LeaveType = balance.LeaveType,
                    TransactionType = "CarryForward",
                    Days = carryForwardDays,
                    AccrualYear = toYear,
                    Remarks = $"Carry-forward from {fromYear} to {toYear}",
                    CreatedDate = DateTime.UtcNow
                });

                userProcessed = true;
                processedEntries++;
                totalCarriedForward += carryForwardDays;
            }

            if (userProcessed)
            {
                processedUsers++;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Carry-forward processed. FromYear {FromYear}, ToYear {ToYear}, Entries {Entries}, Days {Days}",
            fromYear, toYear, processedEntries, totalCarriedForward);

        return new CarryForwardResultResponse
        {
            ProcessedUsers = processedUsers,
            ProcessedEntries = processedEntries,
            TotalCarriedForwardDays = totalCarriedForward,
            Message = "Carry-forward processing completed successfully."
        };
    }
}
