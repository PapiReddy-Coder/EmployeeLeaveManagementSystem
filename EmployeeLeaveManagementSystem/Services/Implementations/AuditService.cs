using System.Text;
using System.Text.Json;
using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class AuditService : IAuditService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AuditService> _logger;

    public AuditService(ApplicationDbContext context, ILogger<AuditService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task LogAsync(AuditCreateRequest request)
    {
        var log = new AuditLog
        {
            UserId = request.UserId,
            UserName = request.UserName,
            ModuleName = request.ModuleName,
            ActionName = request.ActionName,
            EntityName = request.EntityName,
            EntityId = request.EntityId,
            PreviousValues = request.PreviousValues == null ? null : JsonSerializer.Serialize(request.PreviousValues),
            UpdatedValues = request.UpdatedValues == null ? null : JsonSerializer.Serialize(request.UpdatedValues),
            RequestIdentifier = request.RequestIdentifier,
            IpAddress = request.IpAddress,
            CreatedDate = DateTime.UtcNow
        };

        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Audit logged. Module {Module}, Action {Action}, UserId {UserId}", request.ModuleName, request.ActionName, request.UserId);
    }

    public async Task<List<AuditLogResponse>> GetAuditLogsAsync(AuditLogFilterRequest filter)
    {
        var query = _context.AuditLogs.AsQueryable();

        if (filter.UserId.HasValue)
        {
            query = query.Where(x => x.UserId == filter.UserId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.ModuleName))
        {
            query = query.Where(x => x.ModuleName == filter.ModuleName);
        }

        if (filter.FromDate.HasValue)
        {
            query = query.Where(x => x.CreatedDate >= filter.FromDate.Value.Date);
        }

        if (filter.ToDate.HasValue)
        {
            var end = filter.ToDate.Value.Date.AddDays(1);
            query = query.Where(x => x.CreatedDate < end);
        }

        return await query
            .OrderByDescending(x => x.CreatedDate)
            .Take(500)
            .Select(x => new AuditLogResponse
            {
                AuditLogId = x.AuditLogId,
                UserId = x.UserId,
                UserName = x.UserName,
                ModuleName = x.ModuleName,
                ActionName = x.ActionName,
                EntityName = x.EntityName,
                EntityId = x.EntityId,
                PreviousValues = x.PreviousValues,
                UpdatedValues = x.UpdatedValues,
                RequestIdentifier = x.RequestIdentifier,
                IpAddress = x.IpAddress,
                CreatedDate = x.CreatedDate.ToLocalTime().ToString("dd-MM-yyyy hh:mm tt")
            })
            .ToListAsync();
    }

    public async Task<byte[]> ExportCsvAsync(AuditLogFilterRequest filter)
    {
        var logs = await GetAuditLogsAsync(filter);
        return Encoding.UTF8.GetBytes(ToDelimitedText(logs, ","));
    }

    public async Task<byte[]> ExportExcelAsync(AuditLogFilterRequest filter)
    {
        var logs = await GetAuditLogsAsync(filter);
        return Encoding.UTF8.GetBytes(ToDelimitedText(logs, "\t"));
    }

    private static string ToDelimitedText(List<AuditLogResponse> logs, string delimiter)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(delimiter, "AuditLogId", "UserId", "UserName", "Module", "Action", "Entity", "EntityId", "CreatedDate"));
        foreach (var log in logs)
        {
            sb.AppendLine(string.Join(delimiter,
                Escape(log.AuditLogId.ToString()),
                Escape(log.UserId?.ToString() ?? string.Empty),
                Escape(log.UserName ?? string.Empty),
                Escape(log.ModuleName),
                Escape(log.ActionName),
                Escape(log.EntityName ?? string.Empty),
                Escape(log.EntityId ?? string.Empty),
                Escape(log.CreatedDate)));
        }
        return sb.ToString();
    }

    private static string Escape(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\t'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
        return value;
    }
}
