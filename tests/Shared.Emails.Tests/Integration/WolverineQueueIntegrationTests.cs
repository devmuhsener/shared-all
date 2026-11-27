using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using Shared.Emails;
using Shared.TestKit.Emails;
using Shared.TestKit.Extensions;
using Xunit.Abstractions;

namespace Shared.Emails.Tests.Integration;

public sealed class WolverineQueueIntegrationTests(
    SharedEmailsHostFixture fixture,
    ITestOutputHelper output) : SharedEmailsIntegrationTestBase(fixture, output)
{
    [Fact]
    public async Task EnqueueAsync_DispatchesMessageToEmailSender()
    {
        var message = EmailMessageBuilder.AnEmail()
            .To("queue-recipient@stageup.test")
            .WithSubject("Queue integration test")
            .WithPriority(EmailPriority.Standard)
            .Build();

        await QueueServices.ExecuteInScopeAsync<IEmailService>(emailService =>
            emailService.EnqueueAsync(message));

        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline && Fixture.SpyEmailSender.SentEmails.Count == 0)
        {
            await Task.Delay(50);
        }

        Fixture.SpyEmailSender.SentEmails.Should().ContainSingle(email =>
            email.To == message.To &&
            email.Subject == message.Subject &&
            email.Body == message.Body);
    }
}
