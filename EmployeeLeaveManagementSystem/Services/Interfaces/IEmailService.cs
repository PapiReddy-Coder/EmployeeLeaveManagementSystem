using EmployeeLeaveManagementSystem.DTOs;

namespace EmployeeLeaveManagementSystem.Services.Interfaces;

public interface IEmailService
{
    Task SendEmailAsync(EmailMessageDto message, CancellationToken cancellationToken = default);
}
