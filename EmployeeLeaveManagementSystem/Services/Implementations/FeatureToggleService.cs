using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public sealed class FeatureToggleService : IFeatureToggleService
{
    private const string CachePrefix = "feature-toggle:";
    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly IAuditService _audit;

    public FeatureToggleService(ApplicationDbContext context, IMemoryCache cache, IAuditService audit) { _context = context; _cache = cache; _audit = audit; }

    public async Task<FeatureToggleResponse> CreateAsync(CreateFeatureToggleRequest request, int adminId, string adminName, string? correlationId, string? ipAddress, CancellationToken ct = default)
    {
        var key = Normalize(request.Key);
        if (await _context.FeatureToggles.AnyAsync(x => x.FeatureKey == key, ct)) throw new InvalidOperationException($"Feature toggle '{key}' already exists.");
        var entity = new FeatureToggle { FeatureKey = key, DisplayName = request.DisplayName.Trim(), Description = request.Description?.Trim(), IsEnabled = request.IsEnabled, CreatedBy = adminId };
        _context.FeatureToggles.Add(entity);
        await _context.SaveChangesAsync(ct);
        AddHistory(entity, "Created", null, entity.IsEnabled.ToString(), adminId, request.Reason);
        await _context.SaveChangesAsync(ct);
        RemoveCache(key);
        await AuditAsync("CreateFeatureToggle", entity, adminId, adminName, correlationId, ipAddress, null, ToResponse(entity));
        return ToResponse(entity);
    }

    public async Task<FeatureToggleResponse> UpdateAsync(string key, UpdateFeatureToggleRequest request, int adminId, string adminName, string? correlationId, string? ipAddress, CancellationToken ct = default)
    {
        var normalized = Normalize(key);
        var entity = await _context.FeatureToggles.FirstOrDefaultAsync(x => x.FeatureKey == normalized && x.IsActive, ct) ?? throw new KeyNotFoundException("Feature toggle not found.");
        SetOriginalRowVersion(entity, request.RowVersion);
        if (entity.IsCritical && !request.IsEnabled) throw new InvalidOperationException("Critical feature toggles cannot be disabled.");
        var previous = entity.IsEnabled;
        entity.IsEnabled = request.IsEnabled;
        entity.Description = request.Description?.Trim() ?? entity.Description;
        entity.UpdatedBy = adminId; entity.UpdatedDate = DateTime.UtcNow;
        AddHistory(entity, "Updated", previous.ToString(), entity.IsEnabled.ToString(), adminId, request.Reason);
        await SaveAsync(ct);
        RemoveCache(normalized);
        await AuditAsync("UpdateFeatureToggle", entity, adminId, adminName, correlationId, ipAddress, new { IsEnabled = previous }, ToResponse(entity));
        return ToResponse(entity);
    }

    public async Task DeleteAsync(string key, DeleteConfigurationRequest request, int adminId, string adminName, string? correlationId, string? ipAddress, CancellationToken ct = default)
    {
        var normalized = Normalize(key);
        var entity = await _context.FeatureToggles.FirstOrDefaultAsync(x => x.FeatureKey == normalized && x.IsActive, ct) ?? throw new KeyNotFoundException("Feature toggle not found.");
        SetOriginalRowVersion(entity, request.RowVersion);
        if (entity.IsCritical) throw new InvalidOperationException("Critical feature toggles cannot be deleted.");
        entity.IsActive = false; entity.DeletedBy = adminId; entity.DeletedDate = DateTime.UtcNow; entity.DeleteReason = request.Reason;
        AddHistory(entity, "Deleted", entity.IsEnabled.ToString(), null, adminId, request.Reason);
        await SaveAsync(ct);
        RemoveCache(normalized);
        await AuditAsync("DeleteFeatureToggle", entity, adminId, adminName, correlationId, ipAddress, ToResponse(entity), new { entity.IsActive, entity.DeletedDate });
    }

    public async Task<IReadOnlyList<FeatureToggleResponse>> GetAllAsync(CancellationToken ct = default) =>
        (await _context.FeatureToggles.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.FeatureKey).ToListAsync(ct)).Select(ToResponse).ToList();

    public async Task<FeatureToggleResponse> GetByKeyAsync(string key, CancellationToken ct = default) =>
        ToResponse(await _context.FeatureToggles.AsNoTracking().FirstOrDefaultAsync(x => x.FeatureKey == Normalize(key) && x.IsActive, ct) ?? throw new KeyNotFoundException("Feature toggle not found."));

    public async Task<bool> IsEnabledAsync(string key, bool fallback = false, CancellationToken ct = default)
    {
        var normalized = Normalize(key);
        if (_cache.TryGetValue(CachePrefix + normalized, out bool cached)) return cached;
        var enabled = await _context.FeatureToggles.AsNoTracking().Where(x => x.FeatureKey == normalized && x.IsActive).Select(x => (bool?)x.IsEnabled).FirstOrDefaultAsync(ct) ?? fallback;
        _cache.Set(CachePrefix + normalized, enabled, TimeSpan.FromMinutes(10));
        return enabled;
    }

    private static string Normalize(string key) => key.Trim().ToLowerInvariant();
    private void RemoveCache(string key) => _cache.Remove(CachePrefix + Normalize(key));
    private void AddHistory(FeatureToggle entity, string action, string? previous, string? updated, int userId, string? reason) =>
        _context.ConfigurationHistories.Add(new ConfigurationHistory { EntityType = "FeatureToggle", EntityId = entity.FeatureToggleId, ConfigurationKey = entity.FeatureKey, ChangeType = action, PreviousValue = previous, UpdatedValue = updated, ChangedBy = userId, Reason = reason });
    private void SetOriginalRowVersion(FeatureToggle entity, string token) { try { _context.Entry(entity).Property(x => x.RowVersion).OriginalValue = Convert.FromBase64String(token); } catch (FormatException) { throw new ArgumentException("Invalid rowVersion value."); } }
    private async Task SaveAsync(CancellationToken ct) { try { await _context.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { throw new InvalidOperationException("The feature toggle was updated by another administrator. Refresh and try again."); } }
    private Task AuditAsync(string action, FeatureToggle entity, int userId, string userName, string? requestId, string? ip, object? previous, object? updated) =>
        _audit.LogAsync(new AuditCreateRequest { UserId = userId, UserName = userName, ModuleName = "FeatureToggle", ActionName = action, EntityName = "FeatureToggle", EntityId = entity.FeatureToggleId.ToString(), PreviousValues = previous, UpdatedValues = updated, RequestIdentifier = requestId, IpAddress = ip });
    private static FeatureToggleResponse ToResponse(FeatureToggle x) => new() { Id = x.FeatureToggleId, Key = x.FeatureKey, DisplayName = x.DisplayName, Description = x.Description, IsEnabled = x.IsEnabled, IsCritical = x.IsCritical, IsActive = x.IsActive, CreatedDate = x.CreatedDate, UpdatedDate = x.UpdatedDate, RowVersion = Convert.ToBase64String(x.RowVersion) };
}
