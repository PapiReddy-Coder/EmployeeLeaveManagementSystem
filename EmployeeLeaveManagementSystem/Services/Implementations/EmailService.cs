using EmployeeLeaveManagementSystem.DTOs;
using EmployeeLeaveManagementSystem.Services.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace EmployeeLeaveManagementSystem.Services.Implementations;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendEmailAsync(EmailMessageDto message, CancellationToken cancellationToken = default)
    {
        var host = _configuration["SmtpSettings:Host"] ?? Environment.GetEnvironmentVariable("SmtpSettings__Host");
        var portValue = _configuration["SmtpSettings:Port"] ?? Environment.GetEnvironmentVariable("SmtpSettings__Port");
        var username = _configuration["SmtpSettings:Username"] ?? Environment.GetEnvironmentVariable("SmtpSettings__Username");
        var password = _configuration["SmtpSettings:Password"] ?? Environment.GetEnvironmentVariable("SmtpSettings__Password");
        var fromEmail = _configuration["SmtpSettings:FromEmail"] ?? Environment.GetEnvironmentVariable("SmtpSettings__FromEmail") ?? username;
        var fromName = _configuration["SmtpSettings:FromName"] ?? Environment.GetEnvironmentVariable("SmtpSettings__FromName") ?? "Employee Leave Management System";

        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(portValue) ||
            string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(fromEmail))
        {
            _logger.LogWarning("SMTP settings are incomplete. Email was skipped for UserId {UserId}, Email {Email}", message.UserId, message.ToEmail);
            return;
        }

        if (!int.TryParse(portValue, out var port))
        {
            throw new InvalidOperationException("SMTP port is invalid.");
        }

        var email = new MimeMessage();
        email.From.Add(new MailboxAddress(fromName, fromEmail));
        email.To.Add(new MailboxAddress(message.ToName, message.ToEmail));
        email.Subject = message.Subject;
        email.Body = new BodyBuilder { HtmlBody = message.HtmlBody }.ToMessageBody();

        using var smtp = new SmtpClient();
        await smtp.ConnectAsync(host, port, SecureSocketOptions.StartTlsWhenAvailable, cancellationToken);
        await smtp.AuthenticateAsync(username, password, cancellationToken);
        await smtp.SendAsync(email, cancellationToken);
        await smtp.DisconnectAsync(true, cancellationToken);

        _logger.LogInformation("Email sent successfully. UserId {UserId}, Email {Email}, Subject {Subject}",
            message.UserId, message.ToEmail, message.Subject);
    }
}
