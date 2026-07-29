using System.Globalization;
using System.Text.Json;
using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public sealed class SystemConfigurationService : ISystemConfigurationService
{
    private const string CachePrefix = "system-config:";
    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly IAuditService _audit;
    private readonly IConfiguration _fallbackConfiguration;

    public SystemConfigurationService(ApplicationDbContext context, IMemoryCache cache, IAuditService audit, IConfiguration fallbackConfiguration)
    {
        _context = context;
        _cache = cache;
        _audit = audit;
        _fallbackConfiguration = fallbackConfiguration;
    }

    public async Task<SystemConfigurationResponse> CreateAsync(CreateSystemConfigurationRequest request, int adminId, string adminName, string? correlationId, string? ipAddress, CancellationToken ct = default)
    {
        var key = Normalize(request.Key);
        if (await _context.SystemConfigurations.AnyAsync(x => x.ConfigurationKey == key, ct))
            throw new InvalidOperationException($"Configuration '{key}' already exists.");

        ValidateValue(request.Value, request.DataType);
        ValidateBusinessRule(key, request.Value);
        var entity = new SystemConfiguration
        {
            ConfigurationKey = key,
            ConfigurationValue = NormalizeValue(request.Value, request.DataType),
            DataType = request.DataType,
            Category = request.Category.Trim(),
            Description = request.Description?.Trim(),
            IsSensitive = request.IsSensitive,
            CreatedBy = adminId
        };
        _context.SystemConfigurations.Add(entity);
        await _context.SaveChangesAsync(ct);
        await AddHistoryAsync("Configuration", entity.SystemConfigurationId, key, "Created", null, entity.ConfigurationValue, adminId, request.Reason, ct);
        await _context.SaveChangesAsync(ct);
        RemoveCache(key);
        await AuditAsync("CreateConfiguration", entity.SystemConfigurationId, key, adminId, adminName, correlationId, ipAddress, null, ToResponse(entity));
        return ToResponse(entity);
    }

    public async Task<SystemConfigurationResponse> UpdateAsync(int id, UpdateSystemConfigurationRequest request, int adminId, string adminName, string? correlationId, string? ipAddress, CancellationToken ct = default)
    {
        var entity = await _context.SystemConfigurations.FirstOrDefaultAsync(x => x.SystemConfigurationId == id && x.IsActive, ct)
            ?? throw new KeyNotFoundException("Configuration not found.");
        SetOriginalRowVersion(entity, request.RowVersion);
        ValidateValue(request.Value, entity.DataType);
        ValidateBusinessRule(entity.ConfigurationKey, request.Value);
        var previous = entity.ConfigurationValue;
        entity.ConfigurationValue = NormalizeValue(request.Value, entity.DataType);
        entity.Description = request.Description?.Trim() ?? entity.Description;
        entity.UpdatedBy = adminId;
        entity.UpdatedDate = DateTime.UtcNow;
        await AddHistoryAsync("Configuration", entity.SystemConfigurationId, entity.ConfigurationKey, "Updated", previous, entity.ConfigurationValue, adminId, request.Reason, ct);
        await SaveWithConcurrencyAsync(ct);
        RemoveCache(entity.ConfigurationKey);
        await AuditAsync("UpdateConfiguration", entity.SystemConfigurationId, entity.ConfigurationKey, adminId, adminName, correlationId, ipAddress, new { Value = previous }, ToResponse(entity));
        return ToResponse(entity);
    }

    public async Task DeleteAsync(int id, DeleteConfigurationRequest request, int adminId, string adminName, string? correlationId, string? ipAddress, CancellationToken ct = default)
    {
        var entity = await _context.SystemConfigurations.FirstOrDefaultAsync(x => x.SystemConfigurationId == id && x.IsActive, ct)
            ?? throw new KeyNotFoundException("Configuration not found.");
        SetOriginalRowVersion(entity, request.RowVersion);
        entity.IsActive = false;
        entity.DeletedBy = adminId;
        entity.DeletedDate = DateTime.UtcNow;
        entity.DeleteReason = request.Reason;
        await AddHistoryAsync("Configuration", entity.SystemConfigurationId, entity.ConfigurationKey, "Deleted", entity.ConfigurationValue, null, adminId, request.Reason, ct);
        await SaveWithConcurrencyAsync(ct);
        RemoveCache(entity.ConfigurationKey);
        await AuditAsync("DeleteConfiguration", entity.SystemConfigurationId, entity.ConfigurationKey, adminId, adminName, correlationId, ipAddress, ToResponse(entity), new { entity.IsActive, entity.DeletedDate });
    }

    public async Task<IReadOnlyList<SystemConfigurationResponse>> GetAllAsync(CancellationToken ct = default) =>
        (await _context.SystemConfigurations.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Category).ThenBy(x => x.ConfigurationKey).ToListAsync(ct)).Select(ToResponse).ToList();

    public async Task<SystemConfigurationResponse> GetByIdAsync(int id, CancellationToken ct = default) =>
        ToResponse(await _context.SystemConfigurations.AsNoTracking().FirstOrDefaultAsync(x => x.SystemConfigurationId == id && x.IsActive, ct)
            ?? throw new KeyNotFoundException("Configuration not found."));

    public async Task<IReadOnlyList<ConfigurationHistoryResponse>> GetHistoryAsync(string? key, CancellationToken ct = default)
    {
        var query = _context.ConfigurationHistories.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(key)) query = query.Where(x => x.ConfigurationKey == Normalize(key));
        return (await query.OrderByDescending(x => x.ChangedDate).Take(500).ToListAsync(ct)).Select(x => new ConfigurationHistoryResponse
        {
            Id = x.ConfigurationHistoryId, EntityType = x.EntityType, Key = x.ConfigurationKey, ChangeType = x.ChangeType,
            PreviousValue = x.PreviousValue, UpdatedValue = x.UpdatedValue, ChangedBy = x.ChangedBy, ChangedDate = x.ChangedDate, Reason = x.Reason
        }).ToList();
    }

    public async Task<T> GetValueAsync<T>(string key, T fallback, CancellationToken ct = default)
    {
        var normalized = Normalize(key);
        if (_cache.TryGetValue(CachePrefix + normalized, out string? cached) && cached is not null)
            return ConvertValue(cached, fallback);

        var value = await _context.SystemConfigurations.AsNoTracking()
            .Where(x => x.ConfigurationKey == normalized && x.IsActive)
            .Select(x => x.ConfigurationValue)
            .FirstOrDefaultAsync(ct);

        if (value is null)
        {
            var appValue = _fallbackConfiguration[normalized.Replace('.', ':')];
            return appValue is null ? fallback : ConvertValue(appValue, fallback);
        }

        _cache.Set(CachePrefix + normalized, value, TimeSpan.FromMinutes(10));
        return ConvertValue(value, fallback);
    }

    private static string Normalize(string key) => key.Trim().ToLowerInvariant();
    private void RemoveCache(string key) => _cache.Remove(CachePrefix + Normalize(key));


    private static void ValidateBusinessRule(string key, string value)
    {
        if (key is "leave.maximumrequestdurationdays" or "leave.defaultnoticeperioddays" or "password.minimumlength" or "authentication.sessiontimeoutminutes" or "document.maximumfilesizebytes" or "document.maximumattachmentsperleave")
        {
            if (!int.TryParse(value, out var number) || number <= 0) throw new ArgumentException("Configuration value must be greater than zero.");
            if (key == "password.minimumlength" && number is < 6 or > 128) throw new ArgumentException("Minimum password length must be between 6 and 128.");
            if (key == "authentication.sessiontimeoutminutes" && number is < 5 or > 1440) throw new ArgumentException("Session timeout must be between 5 and 1440 minutes.");
        }

        if (key == "document.allowedextensions")
        {
            string[] extensions;
            try { extensions = JsonSerializer.Deserialize<string[]>(value) ?? Array.Empty<string>(); }
            catch (JsonException) { throw new ArgumentException("Allowed extensions must be a JSON string array."); }
            if (extensions.Length == 0) throw new ArgumentException("At least one allowed file extension is required.");
            var blocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".exe", ".dll", ".bat", ".cmd", ".ps1", ".js", ".vbs", ".msi" };
            if (extensions.Any(x => string.IsNullOrWhiteSpace(x) || !x.StartsWith('.') || blocked.Contains(x)))
                throw new ArgumentException("Allowed extensions contain an invalid or unsafe file type.");
        }
    }
    private static void ValidateValue(string value, string dataType)
    {
        _ = dataType switch
        {
            "Integer" when !int.TryParse(value, out _) => throw new ArgumentException("Value must be a valid integer."),
            "Decimal" when !decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out _) => throw new ArgumentException("Value must be a valid decimal."),
            "Boolean" when !bool.TryParse(value, out _) => throw new ArgumentException("Value must be true or false."),
            "DateTime" when !DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _) => throw new ArgumentException("Value must be a valid ISO date/time."),
            "Json" or "StringList" => ValidateJson(value, dataType),
            _ => true
        };
    }

    private static bool ValidateJson(string value, string dataType)
    {
        try
        {
            using var doc = JsonDocument.Parse(value);
            if (dataType == "StringList" && doc.RootElement.ValueKind != JsonValueKind.Array)
                throw new ArgumentException("StringList value must be a JSON array.");
            return true;
        }
        catch (JsonException) { throw new ArgumentException("Value must be valid JSON."); }
    }

    private static string NormalizeValue(string value, string dataType) => dataType switch
    {
        "Boolean" => bool.Parse(value).ToString().ToLowerInvariant(),
        "Integer" => int.Parse(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
        "Decimal" => decimal.Parse(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
        _ => value.Trim()
    };

    private static T ConvertValue<T>(string value, T fallback)
    {
        try
        {
            if (typeof(T) == typeof(string)) return (T)(object)value;
            if (typeof(T) == typeof(string[])) return (T)(object)(JsonSerializer.Deserialize<string[]>(value) ?? Array.Empty<string>());
            if (typeof(T) == typeof(bool)) return (T)(object)bool.Parse(value);
            if (typeof(T) == typeof(int)) return (T)(object)int.Parse(value, CultureInfo.InvariantCulture);
            if (typeof(T) == typeof(long)) return (T)(object)long.Parse(value, CultureInfo.InvariantCulture);
            if (typeof(T) == typeof(decimal)) return (T)(object)decimal.Parse(value, CultureInfo.InvariantCulture);
            return JsonSerializer.Deserialize<T>(value) ?? fallback;
        }
        catch { return fallback; }
    }

    private void SetOriginalRowVersion(SystemConfiguration entity, string token)
    {
        try { _context.Entry(entity).Property(x => x.RowVersion).OriginalValue = Convert.FromBase64String(token); }
        catch (FormatException) { throw new ArgumentException("Invalid rowVersion value."); }
    }

    private async Task SaveWithConcurrencyAsync(CancellationToken ct)
    {
        try { await _context.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new InvalidOperationException("The configuration was updated by another administrator. Refresh and try again."); }
    }

    private Task AddHistoryAsync(string type, int id, string key, string action, string? previous, string? updated, int userId, string? reason, CancellationToken ct)
    {
        _context.ConfigurationHistories.Add(new ConfigurationHistory { EntityType = type, EntityId = id, ConfigurationKey = key, ChangeType = action, PreviousValue = previous, UpdatedValue = updated, ChangedBy = userId, Reason = reason });
        return Task.CompletedTask;
    }

    private Task AuditAsync(string action, int id, string key, int userId, string userName, string? requestId, string? ip, object? previous, object? updated) =>
        _audit.LogAsync(new AuditCreateRequest { UserId = userId, UserName = userName, ModuleName = "SystemConfiguration", ActionName = action, EntityName = "SystemConfiguration", EntityId = id.ToString(), PreviousValues = previous, UpdatedValues = updated, RequestIdentifier = requestId, IpAddress = ip });

    private static SystemConfigurationResponse ToResponse(SystemConfiguration x) => new()
    {
        Id = x.SystemConfigurationId, Key = x.ConfigurationKey, Value = x.IsSensitive ? "********" : x.ConfigurationValue,
        DataType = x.DataType, Category = x.Category, Description = x.Description, IsSensitive = x.IsSensitive, IsActive = x.IsActive,
        CreatedDate = x.CreatedDate, UpdatedDate = x.UpdatedDate, RowVersion = Convert.ToBase64String(x.RowVersion)
    };
}
