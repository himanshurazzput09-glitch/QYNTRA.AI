using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Qyntra.Application.Interfaces;

namespace Qyntra.Infrastructure.Services;

public class SmtpEmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(IConfiguration config, ILogger<SmtpEmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_config["Email:SmtpUser"]) &&
        !string.IsNullOrWhiteSpace(_config["Email:SmtpPass"]);

    public async Task SendEmailAsync(string toEmail, string subject, string htmlBody)
    {
        if (!IsConfigured)
        {
            _logger.LogInformation("SMTP not configured. Email to {To} | Subject: {Subject} | Body: {Body}", toEmail, subject, htmlBody);
            return;
        }

        var host = _config["Email:SmtpHost"] ?? "smtp.gmail.com";
        var port = int.TryParse(_config["Email:SmtpPort"], out var p) ? p : 587;
        var user = _config["Email:SmtpUser"]!;
        var pass = _config["Email:SmtpPass"]!;
        var fromEmail = string.IsNullOrWhiteSpace(_config["Email:FromEmail"]) ? user : _config["Email:FromEmail"]!;
        var fromName = _config["Email:FromName"] ?? "QYNTRA AI Security";

        using var client = new SmtpClient(host, port)
        {
            Credentials = new NetworkCredential(user, pass),
            EnableSsl = true
        };

        using var message = new MailMessage
        {
            From = new MailAddress(fromEmail, fromName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };
        message.To.Add(toEmail);

        await client.SendMailAsync(message);
    }
}
