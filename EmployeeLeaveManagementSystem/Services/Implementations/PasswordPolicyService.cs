using EmployeeLeaveManagementSystem.Services.Interfaces;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public sealed class PasswordPolicyService : IPasswordPolicyService
{
    private readonly ISystemConfigurationService _configuration;
    public PasswordPolicyService(ISystemConfigurationService configuration) => _configuration = configuration;

    public async Task ValidateAsync(string password, CancellationToken ct = default)
    {
        var minimumLength = await _configuration.GetValueAsync("password.minimumlength", 8, ct);
        var requireUpper = await _configuration.GetValueAsync("password.requireuppercase", true, ct);
        var requireLower = await _configuration.GetValueAsync("password.requirelowercase", true, ct);
        var requireNumber = await _configuration.GetValueAsync("password.requirenumeric", true, ct);
        var requireSpecial = await _configuration.GetValueAsync("password.requirespecialcharacter", true, ct);
        var errors = new List<string>();
        if (password.Length < minimumLength) errors.Add($"at least {minimumLength} characters");
        if (requireUpper && !password.Any(char.IsUpper)) errors.Add("an uppercase letter");
        if (requireLower && !password.Any(char.IsLower)) errors.Add("a lowercase letter");
        if (requireNumber && !password.Any(char.IsDigit)) errors.Add("a numeric character");
        if (requireSpecial && !password.Any(ch => !char.IsLetterOrDigit(ch))) errors.Add("a special character");
        if (errors.Count > 0) throw new ArgumentException("Password must contain " + string.Join(", ", errors) + ".");
    }
}
