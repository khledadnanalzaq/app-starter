using System.Net;
using System.Net.Mail;
using AppStarter.Application.Services.Notifications;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AppStarter.Infrastructure.Notifications
{
    /// <summary>
    /// "Email" section of appsettings.json. The password is a secret:
    /// user-secrets on your machine (dotnet user-secrets set "Email:Password" "..."), environment variable Email__Password on the server.
    /// </summary>
    public class EmailOptions
    {
        public const string SectionName = "Email";

        public string? Host { get; set; }
        public int Port { get; set; } = 587;
        public bool EnableSsl { get; set; } = true;
        public string? UserName { get; set; }
        public string? Password { get; set; }
        public string FromEmail { get; set; } = "no-reply@example.com";
        public string FromName { get; set; } = "AppStarter";
    }

    /// <summary>Sends real emails through an SMTP server (Gmail, Outlook, your hosting's mail server...).</summary>
    public class SmtpEmailSender : IEmailSender
    {
        private readonly EmailOptions _options;
        private readonly ILogger<SmtpEmailSender> _logger;

        public SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> logger)
        {
            _options = options.Value;
            _logger = logger;
        }

        public async Task<bool> SendAsync(string toEmail, string subject, string htmlBody)
        {
            try
            {
                using var message = new MailMessage
                {
                    From = new MailAddress(_options.FromEmail, _options.FromName),
                    Subject = subject,
                    Body = htmlBody,
                    IsBodyHtml = true,
                };
                message.To.Add(toEmail);

                using var client = new SmtpClient(_options.Host, _options.Port)
                {
                    EnableSsl = _options.EnableSsl,
                    Credentials = new NetworkCredential(_options.UserName, _options.Password),
                };

                await client.SendMailAsync(message);
                return true;
            }
            catch (Exception ex)
            {
                // Never let a mail problem crash the page; log it and report failure.
                _logger.LogError(ex, "Failed to send email \"{Subject}\" to {To}.", subject, toEmail);
                return false;
            }
        }
    }

    /// <summary>Development: the email is written to the log (console + Logs folder) instead of being sent.</summary>
    public class LogEmailSender : IEmailSender
    {
        private readonly ILogger<LogEmailSender> _logger;

        public LogEmailSender(ILogger<LogEmailSender> logger) => _logger = logger;

        public Task<bool> SendAsync(string toEmail, string subject, string htmlBody)
        {
            _logger.LogWarning("[DEV EMAIL] To: {To} | Subject: {Subject}\n{Body}", toEmail, subject, htmlBody);
            return Task.FromResult(true);
        }
    }

    /// <summary>Writes the SMS to the log. Replace with a real provider before going live.</summary>
    public class LogSmsSender : ISmsSender
    {
        private readonly ILogger<LogSmsSender> _logger;

        public LogSmsSender(ILogger<LogSmsSender> logger) => _logger = logger;

        public Task<bool> SendAsync(string phoneNumber, string message)
        {
            _logger.LogWarning("[DEV SMS] To: {Phone} | {Message}", phoneNumber, message);
            return Task.FromResult(true);
        }
    }

    public static class NotificationExtensions
    {
        public static IServiceCollection AddNotifications(this IServiceCollection services, IConfiguration configuration)
        {
            var section = configuration.GetSection(EmailOptions.SectionName);
            services.Configure<EmailOptions>(section);

            // A real SMTP server only when one is configured; otherwise emails go to the log.
            if (string.IsNullOrWhiteSpace(section["Host"]))
                services.AddScoped<IEmailSender, LogEmailSender>();
            else
                services.AddScoped<IEmailSender, SmtpEmailSender>();

            services.AddScoped<ISmsSender, LogSmsSender>();
            return services;
        }
    }
}
