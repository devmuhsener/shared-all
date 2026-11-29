using System.Collections.Concurrent;
using Shared.Emails;

namespace Shared.TestKit.Mail;

public sealed class SpyEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _sentEmails = new();

    public IReadOnlyCollection<EmailMessage> SentEmails => _sentEmails.ToArray();

    public Task SendAsync(
        string to,
        string subject,
        string htmlBody,
        string? textBody = null,
        CancellationToken ct = default)
    {
        return SendAsync(new EmailMessage(to, subject, htmlBody, EmailPriority.Standard), ct);
    }

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        _sentEmails.Enqueue(message);
        return Task.CompletedTask;
    }

    public async Task<EmailMessage?> WaitForEmailAsync(string recipientEmail, TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(5));
        while (DateTime.UtcNow < deadline)
        {
            var match = _sentEmails.FirstOrDefault(m =>
                string.Equals(m.To, recipientEmail, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                return match;
            }

            await Task.Delay(25);
        }

        return null;
    }

    public void Clear()
    {
        while (_sentEmails.TryDequeue(out _))
        {
        }
    }
}
