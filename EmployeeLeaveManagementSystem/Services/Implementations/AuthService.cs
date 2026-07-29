using EmployeeLeaveManagementSystem.Data;
using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class AuthService : IAuthService
{
    private readonly ApplicationDbContext _context;
    private readonly IJwtService _jwtService;
    private readonly ILogger<AuthService> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuthService(ApplicationDbContext context, IJwtService jwtService, ILogger<AuthService> logger)
        : this(context, jwtService, logger, new HttpContextAccessor()) { }

    public AuthService(ApplicationDbContext context, IJwtService jwtService, ILogger<AuthService> logger, IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _jwtService = jwtService;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        _logger.LogInformation("Login attempt for email {Email}", request.Email);

        var user = await _context.Users.FirstOrDefaultAsync(x => x.Email == request.Email);

        if (user == null)
        {
            await RecordLoginAsync(null, request.Email, false, "Invalid email or password.");
            _logger.LogWarning("Invalid login attempt for email {Email}", request.Email);
            throw new UnauthorizedAccessException("Invalid email or password.");
        }   

        if (!user.IsActive)
        {
            await RecordLoginAsync(user.UserId, request.Email, false, "User account is inactive.");
            _logger.LogWarning("Inactive user login attempt. UserId {UserId}", user.UserId);
            throw new UnauthorizedAccessException("User account is inactive. Please contact administrator.");
        }

        var isPasswordValid = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);
        if (!isPasswordValid)
        {
            await RecordLoginAsync(user.UserId, request.Email, false, "Invalid email or password.");
            _logger.LogWarning("Invalid password attempt for UserId {UserId}", user.UserId);
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        await RecordLoginAsync(user.UserId, request.Email, true, null);
        var (token, expiresAt) = await _jwtService.GenerateTokenAsync(user);
        _logger.LogInformation("Login successful. UserId {UserId}, Role {Role}", user.UserId, user.Role);

        return new LoginResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role
        };
    }
    private async Task RecordLoginAsync(int? userId, string email, bool successful, string? reason)
    {
        var http = _httpContextAccessor.HttpContext;
        _context.LoginHistories.Add(new EmployeeLeaveManagementSystem.Models.LoginHistory
        {
            UserId = userId, AttemptedEmail = email, IsSuccessful = successful, FailureReason = reason,
            IpAddress = http?.Connection.RemoteIpAddress?.ToString(),
            UserAgent = http?.Request.Headers.UserAgent.ToString(), LoginDate = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();
    }
}
