namespace AppStarter.Application.Services.Notifications
{
    /// <summary>
    /// Sends an email. The code that sends never knows HOW:
    ///   - "Email:Host" set in appsettings  -> SmtpEmailSender (a real email)
    ///   - "Email:Host" empty (development) -> LogEmailSender (the email is written to the log/console)
    /// </summary>
    public interface IEmailSender
    {
        Task<bool> SendAsync(string toEmail, string subject, string htmlBody);
    }

    /// <summary>
    /// Sends an SMS. Every SMS company has its own API, so the template ships LogSmsSender only
    /// (writes the SMS to the log). To go live: write e.g. "MySmsCompanySender : ISmsSender" and
    /// register it instead (see docs).
    /// </summary>
    public interface ISmsSender
    {
        Task<bool> SendAsync(string phoneNumber, string message);
    }
}
