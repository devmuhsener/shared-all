using System.Transactions;
using Shared.Wolverine;

namespace Shared.Emails.Tests.Unit;

using AwesomeAssertions;
using NSubstitute;
using Wolverine;

public sealed class WolverineEmailQueueTests
{
    private readonly IOutboxCoordinator _coordinatorMock;
    private readonly WolverineEmailQueue _sut;

    public WolverineEmailQueueTests()
    {
        _coordinatorMock = Substitute.For<IOutboxCoordinator>();
        _sut = new WolverineEmailQueue(_coordinatorMock);
    }

    private EmailMessage GetEmailMessage(EmailPriority priority = EmailPriority.Standard)
    {
        return new EmailMessage(
            To: "ali@stageup.com",
            Subject: "Doğrulama Kodu",
            Body: "<h1>Kod: 123456</h1>",
            Priority: priority);
    }

    [Fact]
    public async Task EnqueueAsync_WhenPriorityIsCritical_PublishesSendCriticalEmailCommand()
    {
        // Arrange
        var message = GetEmailMessage(EmailPriority.Critical);

        // Act
        await _sut.EnqueueAsync(message);

        // Assert
        await _coordinatorMock.Received(1).PublishAsync(
            Arg.Is<SendCriticalEmailCommand>(cmd =>
                cmd.To == message.To &&
                cmd.Subject == message.Subject &&
                cmd.Body == message.Body));
    }

    [Fact]
    public async Task EnqueueAsync_WhenPriorityIsStandard_PublishesSendStandardEmailCommand()
    {
        // Arrange
        var message = GetEmailMessage(EmailPriority.Standard);

        // Act
        await _sut.EnqueueAsync(message);

        // Assert
        await _coordinatorMock.Received(1).PublishAsync(
            Arg.Is<SendStandardEmailCommand>(cmd =>
                cmd.To == message.To &&
                cmd.Subject == message.Subject &&
                cmd.Body == message.Body));
    }

    [Fact]
    public async Task EnqueueAsync_WhenPriorityIsMarketing_PublishesSendMarketingEmailCommand()
    {
        // Arrange
        var message = GetEmailMessage(EmailPriority.Marketing);

        // Act
        await _sut.EnqueueAsync(message);

        // Assert
        await _coordinatorMock.Received(1).PublishAsync(
            Arg.Is<SendMarketingEmailCommand>(cmd =>
                cmd.To == message.To &&
                cmd.Subject == message.Subject &&
                cmd.Body == message.Body));
    }

    [Fact]
    public async Task EnqueueAsync_WhenPriorityIsOutOfRange_ThrowsArgumentOutOfRangeExceptionAndDoesNotPublish()
    {
        // Arrange
        var invalidPriority = (EmailPriority)999;
        var message = GetEmailMessage(invalidPriority);

        // Act
        var act = async () => await _sut.EnqueueAsync(message);

        // Assert
        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
        await _coordinatorMock.DidNotReceiveWithAnyArgs().PublishAsync(Arg.Any<object>());
    }
}