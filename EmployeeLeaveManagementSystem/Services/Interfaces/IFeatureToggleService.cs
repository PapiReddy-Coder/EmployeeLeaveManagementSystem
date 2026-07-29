using EmployeeLeaveManagementSystem.DTOs;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface IFeatureToggleService
{
    Task<FeatureToggleResponse> CreateAsync(CreateFeatureToggleRequest request, int adminId, string adminName, string? correlationId, string? ipAddress, CancellationToken ct = default);
    Task<FeatureToggleResponse> UpdateAsync(string key, UpdateFeatureToggleRequest request, int adminId, string adminName, string? correlationId, string? ipAddress, CancellationToken ct = default);
    Task DeleteAsync(string key, DeleteConfigurationRequest request, int adminId, string adminName, string? correlationId, string? ipAddress, CancellationToken ct = default);
    Task<IReadOnlyList<FeatureToggleResponse>> GetAllAsync(CancellationToken ct = default);
    Task<FeatureToggleResponse> GetByKeyAsync(string key, CancellationToken ct = default);
    Task<bool> IsEnabledAsync(string key, bool fallback = false, CancellationToken ct = default);
}
