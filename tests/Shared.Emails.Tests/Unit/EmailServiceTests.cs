using AwesomeAssertions;
using NSubstitute;

namespace Shared.Emails.Tests.Unit;

public sealed class EmailServiceTests
{
    private readonly IEmailQueue _queue = Substitute.For<IEmailQueue>();
    private readonly IEmailSender _sender = Substitute.For<IEmailSender>();
    private readonly EmailService _sut;

    public EmailServiceTests() => _sut = new EmailService(_queue, _sender);

    [Fact]
    public async Task EnqueueAsync_ForwardsMessageAndCancellationToken()
    {
        var message = new EmailMessage("a@test.local", "subject", "body", EmailPriority.Standard);
        using var cts = new CancellationTokenSource();

        await _sut.EnqueueAsync(message, cts.Token);

        await _queue.Received(1).EnqueueAsync(message, cts.Token);
    }

    [Fact]
    public async Task SendEmailAsync_ForwardsMessageFieldsAndCancellationToken()
    {
        var message = new EmailMessage("a@test.local", "subject", "body", EmailPriority.Critical);
        using var cts = new CancellationTokenSource();

        await _sut.SendEmailAsync(message, cts.Token);

        await _sender.Received(1).SendAsync(message.To, message.Subject, message.Body, ct: cts.Token);
    }
}
