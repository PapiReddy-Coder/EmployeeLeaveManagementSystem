using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EmployeeLeaveManagementSystem.Models;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.IdentityModel.Tokens;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class JwtService : IJwtService
{
    private readonly IConfiguration _configuration;
    private readonly ISystemConfigurationService _systemConfiguration;
    public JwtService(IConfiguration configuration, ISystemConfigurationService systemConfiguration)
    {
        _configuration = configuration;
        _systemConfiguration = systemConfiguration;
    }

    public async Task<(string Token, DateTime ExpiresAt)> GenerateTokenAsync(User user, CancellationToken ct = default)
    {
        var key = _configuration["JwtSettings:Key"] ?? throw new InvalidOperationException("JWT key missing.");
        var fallbackMinutes = _configuration.GetValue("JwtSettings:ExpiryMinutes", 60);
        var expiryMinutes = await _systemConfiguration.GetValueAsync("authentication.sessiontimeoutminutes", fallbackMinutes, ct);
        expiryMinutes = Math.Clamp(expiryMinutes, 5, 1440);
        var expiresAt = DateTime.UtcNow.AddMinutes(expiryMinutes);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role)
        };
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(_configuration["JwtSettings:Issuer"], _configuration["JwtSettings:Audience"], claims, expires: expiresAt, signingCredentials: credentials);
        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
