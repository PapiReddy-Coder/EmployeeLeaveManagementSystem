using EmployeeLeaveManagementSystem.DTOs;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface ICarryForwardService
{
    Task<CarryForwardResultResponse> ProcessCarryForwardAsync(int fromYear, int toYear, CancellationToken cancellationToken = default);
}
