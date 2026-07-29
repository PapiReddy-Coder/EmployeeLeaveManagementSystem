using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class HolidayCalendarService : IHolidayCalendarService
{
    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;

    public HolidayCalendarService(ApplicationDbContext context,IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<HolidayResponse> AddHolidayAsync(CreateHolidayRequest request)
    {
        ValidateScope(request.ScopeType, request.DepartmentId, request.Region);

        var holiday = new HolidayCalendar
        {
            HolidayName = request.HolidayName.Trim(),
            HolidayDate = request.HolidayDate.Date,
            ScopeType = request.ScopeType,
            DepartmentId = request.DepartmentId,
            Region = request.Region,
            IsOptional = request.IsOptional,
            IsActive = true,
            CreatedDate = DateTime.UtcNow
        };

        _context.HolidayCalendars.Add(holiday);
        await _context.SaveChangesAsync();
        RemoveHolidayCache();
        return await MapAsync(holiday.HolidayCalendarId);
    }

    public async Task<HolidayResponse> UpdateHolidayAsync(int id, UpdateHolidayRequest request)
    {
        ValidateScope(request.ScopeType, request.DepartmentId, request.Region);

        var holiday = await _context.HolidayCalendars.FirstOrDefaultAsync(x => x.HolidayCalendarId == id && x.IsActive)
            ?? throw new KeyNotFoundException("Holiday not found.");

        holiday.HolidayName = request.HolidayName.Trim();
        holiday.HolidayDate = request.HolidayDate.Date;
        holiday.ScopeType = request.ScopeType;
        holiday.DepartmentId = request.DepartmentId;
        holiday.Region = request.Region;
        holiday.IsOptional = request.IsOptional;
        holiday.UpdatedDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        RemoveHolidayCache();
        return await MapAsync(id);
    }

    public async Task DeleteHolidayAsync(int id)
    {
        var holiday = await _context.HolidayCalendars.FirstOrDefaultAsync(x => x.HolidayCalendarId == id && x.IsActive)
            ?? throw new KeyNotFoundException("Holiday not found.");

        holiday.IsActive = false;
        holiday.UpdatedDate = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        RemoveHolidayCache();
    }

    public async Task<List<HolidayResponse>> ListHolidaysAsync(
        int year,
        int? month = null)
    {
        var cacheKey =
            $"master:holidays:{year}:{month?.ToString() ?? "all"}";

        if (_cache.TryGetValue<List<HolidayResponse>>(
                cacheKey,
                out var cachedHolidays)
            && cachedHolidays is not null)
        {
            return cachedHolidays;
        }

        var query = _context.HolidayCalendars
            .AsNoTracking()
            .Where(x =>
                x.IsActive &&
                x.HolidayDate.Year == year);

        if (month.HasValue)
        {
            query = query.Where(x =>
                x.HolidayDate.Month == month.Value);
        }

        var holidays = await query
            .OrderBy(x => x.HolidayDate)
            .Select(x => new HolidayResponse
            {
                HolidayCalendarId = x.HolidayCalendarId,
                HolidayName = x.HolidayName,
                HolidayDate = x.HolidayDate,
                ScopeType = x.ScopeType,
                DepartmentId = x.DepartmentId,
                DepartmentName = x.Department != null
                    ? x.Department.DepartmentName
                    : null,
                Region = x.Region,
                IsOptional = x.IsOptional,
                IsActive = x.IsActive
            })
            .ToListAsync();

        _cache.Set(
            cacheKey,
            holidays,
            TimeSpan.FromMinutes(30));

        return holidays;
    }

    private void RemoveHolidayCache()
    {
        // Versioned keys make stale entries expire naturally; current-year common keys are proactively removed.
        var year = DateTime.UtcNow.Year;
        _cache.Remove($"master:holidays:{year}:all");
        for (var month = 1; month <= 12; month++) _cache.Remove($"master:holidays:{year}:{month}");
    }

    private static void ValidateScope(string scopeType, int? departmentId, string? region)
    {
        var allowed = new[] { "Global", "Department", "Region" };
        if (!allowed.Contains(scopeType))
        {
            throw new InvalidOperationException("Holiday scope must be Global, Department, or Region.");
        }

        if (scopeType == "Department" && !departmentId.HasValue)
        {
            throw new InvalidOperationException("DepartmentId is required for department-specific holidays.");
        }

        if (scopeType == "Region" && string.IsNullOrWhiteSpace(region))
        {
            throw new InvalidOperationException("Region is required for region-specific holidays.");
        }
    }

    private async Task<HolidayResponse> MapAsync(int id)
    {
        var holiday = await _context.HolidayCalendars
            .Include(x => x.Department)
            .FirstAsync(x => x.HolidayCalendarId == id);

        return new HolidayResponse
        {
            HolidayCalendarId = holiday.HolidayCalendarId,
            HolidayName = holiday.HolidayName,
            HolidayDate = holiday.HolidayDate,
            ScopeType = holiday.ScopeType,
            DepartmentId = holiday.DepartmentId,
            DepartmentName = holiday.Department?.DepartmentName,
            Region = holiday.Region,
            IsOptional = holiday.IsOptional,
            IsActive = holiday.IsActive
        };
    }
}
