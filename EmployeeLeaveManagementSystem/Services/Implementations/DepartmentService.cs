using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class DepartmentService : IDepartmentService
{
    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;

    private const string CacheKey = "master:departments";

    public DepartmentService(
        ApplicationDbContext context,
        IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<DepartmentResponse> CreateAsync(
        CreateDepartmentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.DepartmentName))
        {
            throw new InvalidOperationException(
                "Department name is required.");
        }

        var departmentName = request.DepartmentName.Trim();

        var exists = await _context.Departments
            .AsNoTracking()
            .AnyAsync(x =>
                x.DepartmentName == departmentName &&
                x.IsActive);

        if (exists)
        {
            throw new InvalidOperationException(
                "Department already exists.");
        }

        var department = new Department
        {
            DepartmentName = departmentName,
            IsActive = true,
            CreatedDate = DateTime.UtcNow
        };

        _context.Departments.Add(department);
        await _context.SaveChangesAsync();

        // Clear cached department list after data changes.
        _cache.Remove(CacheKey);

        return Map(department);
    }

    public async Task<List<DepartmentResponse>> ListAsync()
    {
        if (_cache.TryGetValue<List<DepartmentResponse>>(
                CacheKey,
                out var cachedDepartments)
            && cachedDepartments is not null)
        {
            return cachedDepartments;
        }

        var departments = await _context.Departments
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.DepartmentName)
            .Select(x => new DepartmentResponse
            {
                DepartmentId = x.DepartmentId,
                DepartmentName = x.DepartmentName,
                IsActive = x.IsActive
            })
            .ToListAsync();

        _cache.Set(
            CacheKey,
            departments,
            TimeSpan.FromMinutes(30));

        return departments;
    }

    private static DepartmentResponse Map(
        Department department)
    {
        return new DepartmentResponse
        {
            DepartmentId = department.DepartmentId,
            DepartmentName = department.DepartmentName,
            IsActive = department.IsActive
        };
    }
}