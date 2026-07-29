using EmployeeLeaveManagementSystem.DTOs;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface IApprovalDelegationService
{
    Task<DelegationResponse> CreateDelegationAsync(CreateDelegationRequest request, int currentUserId, string currentUserRole);
    Task RevokeDelegationAsync(int delegationId, int currentUserId, string currentUserRole);
    Task<List<DelegationResponse>> GetDelegationsAsync();
    Task ActivateAndExpireDelegationsAsync(CancellationToken cancellationToken = default);
    Task<int?> ResolveActiveDelegateAsync(int managerId, DateTime onDate);
}
