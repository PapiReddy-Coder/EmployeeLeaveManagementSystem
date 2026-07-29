namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface ILeaveAccrualService
{
    Task RunMonthlyAccrualAsync(CancellationToken cancellationToken = default);
}
