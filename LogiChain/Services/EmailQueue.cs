using System.Threading.Channels;
using LogiChain.Interfaces;

namespace LogiChain.Services
{
    public record EmailMessage(string To, string Subject, string HtmlBody);

    public interface IEmailQueue
    {
        void Enqueue(EmailMessage message);
    }

    // Emails are sent by a background worker so a slow SMTP server never blocks a page request
    public class EmailQueue : IEmailQueue
    {
        private readonly Channel<EmailMessage> _channel =
            Channel.CreateBounded<EmailMessage>(new BoundedChannelOptions(500) { FullMode = BoundedChannelFullMode.DropOldest });

        public void Enqueue(EmailMessage message) => _channel.Writer.TryWrite(message);

        public IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
    }

    public class EmailBackgroundService : BackgroundService
    {
        private readonly EmailQueue _queue;
        private readonly IServiceProvider _services;
        private readonly ILogger<EmailBackgroundService> _logger;

        public EmailBackgroundService(EmailQueue queue, IServiceProvider services, ILogger<EmailBackgroundService> logger)
        {
            _queue = queue;
            _services = services;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await foreach (var message in _queue.ReadAllAsync(stoppingToken))
                {
                    try
                    {
                        using var scope = _services.CreateScope();
                        var sender = scope.ServiceProvider.GetRequiredService<IEmailSenderService>();
                        await sender.SendEmailAsync(message.To, message.Subject, message.HtmlBody);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to send email to {To}", message.To);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // shutting down
            }
        }
    }
}
