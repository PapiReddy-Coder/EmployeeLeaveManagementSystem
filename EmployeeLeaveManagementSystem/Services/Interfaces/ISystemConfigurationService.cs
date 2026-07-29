using EmployeeLeaveManagementSystem.DTOs;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface ISystemConfigurationService
{
    Task<SystemConfigurationResponse> CreateAsync(CreateSystemConfigurationRequest request, int adminId, string adminName, string? correlationId, string? ipAddress, CancellationToken ct = default);
    Task<SystemConfigurationResponse> UpdateAsync(int id, UpdateSystemConfigurationRequest request, int adminId, string adminName, string? correlationId, string? ipAddress, CancellationToken ct = default);
    Task DeleteAsync(int id, DeleteConfigurationRequest request, int adminId, string adminName, string? correlationId, string? ipAddress, CancellationToken ct = default);
    Task<IReadOnlyList<SystemConfigurationResponse>> GetAllAsync(CancellationToken ct = default);
    Task<SystemConfigurationResponse> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<ConfigurationHistoryResponse>> GetHistoryAsync(string? key, CancellationToken ct = default);
    Task<T> GetValueAsync<T>(string key, T fallback, CancellationToken ct = default);
}
