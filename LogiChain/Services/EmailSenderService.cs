using System.Net;
using System.Net.Mail;
using LogiChain.Interfaces;

namespace LogiChain.Services
{
    public class EmailSenderService : IEmailSenderService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailSenderService> _logger;

        public EmailSenderService(IConfiguration configuration, ILogger<EmailSenderService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string htmlMessage)
        {
            var settings = _configuration.GetSection("EmailSettings");
            var smtpServer = settings["SmtpServer"];
            var senderEmail = settings["SenderEmail"];
            var username = settings["Username"];
            var password = settings["Password"];

            // Not configured (empty or still the sample values): log instead of failing
            if (string.IsNullOrWhiteSpace(smtpServer) || string.IsNullOrWhiteSpace(senderEmail) ||
                string.IsNullOrWhiteSpace(password) || senderEmail.StartsWith("your-", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("EmailSettings are not configured; skipped email to {To}: {Subject}", toEmail, subject);
                return;
            }

            var port = int.TryParse(settings["Port"], out var p) ? p : 587;

            using var client = new SmtpClient(smtpServer, port)
            {
                Credentials = new NetworkCredential(username, password),
                EnableSsl = true
            };

            using var mailMessage = new MailMessage
            {
                From = new MailAddress(senderEmail, settings["SenderName"] ?? "LogiChain"),
                Subject = subject,
                Body = htmlMessage,
                IsBodyHtml = true
            };
            mailMessage.To.Add(toEmail);

            await client.SendMailAsync(mailMessage);
            _logger.LogInformation("Email sent to {To}: {Subject}", toEmail, subject);
        }
    }
}
