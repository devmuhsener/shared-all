using AwesomeAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shared.Emails.Wolverine;

namespace Shared.Emails.Tests.Unit;

public sealed class WolverineEmailHandlerTests
{
    private readonly IEmailSender _sender = Substitute.For<IEmailSender>();
    private readonly WolverineEmailHandler _sut;

    public WolverineEmailHandlerTests() =>
        _sut = new WolverineEmailHandler(_sender, NullLogger<WolverineEmailHandler>.Instance);

    [Theory]
    [InlineData("critical")]
    [InlineData("standard")]
    [InlineData("marketing")]
    public async Task HandleAsync_ForwardsCommandToSender(string priority)
    {
        const string to = "a@test.local";
        const string subject = "subject";
        const string body = "body";
        using var cts = new CancellationTokenSource();

        switch (priority)
        {
            case "critical":
                await _sut.HandleAsync(new SendCriticalEmailCommand(to, subject, body), cts.Token);
                break;
            case "standard":
                await _sut.HandleAsync(new SendStandardEmailCommand(to, subject, body), cts.Token);
                break;
            default:
                await _sut.HandleAsync(new SendMarketingEmailCommand(to, subject, body), cts.Token);
                break;
        }

        await _sender.Received(1).SendAsync(to, subject, body, ct: cts.Token);
    }

    [Fact]
    public async Task HandleAsync_WhenSenderFails_PropagatesException()
    {
        var expected = new InvalidOperationException("SMTP unavailable");
        _sender.SendAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), ct: Arg.Any<CancellationToken>())
            .Returns<Task>(_ => throw expected);

        var act = () => _sut.HandleAsync(new SendStandardEmailCommand("a@test.local", "subject", "body"));

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("SMTP unavailable");
    }
}
