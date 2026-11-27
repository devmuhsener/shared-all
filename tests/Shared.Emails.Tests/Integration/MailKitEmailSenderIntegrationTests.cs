using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using Shared.Emails;
using Shared.TestKit.Emails;
using Xunit.Abstractions;

namespace Shared.Emails.Tests.Integration;

public sealed class MailKitEmailSenderIntegrationTests(
    SharedEmailsHostFixture fixture,
    ITestOutputHelper output) : SharedEmailsIntegrationTestBase(fixture, output)
{
    [Fact]
    public async Task SendAsync_DeliversMessageToMailDev()
    {
        var message = EmailMessageBuilder.AnEmail()
            .To("mailkit-recipient@stageup.test")
            .WithSubject("MailKit integration test")
            .WithBody("<h1>MailKit body</h1>")
            .Build();

        var sender = MailKitServices.GetRequiredService<IEmailSender>();
        await sender.SendAsync(message);

        var email = await MailDev.WaitForEmailAsync(message.To);

        email.Should().NotBeNull();
        email!["subject"]?.GetValue<string>().Should().Be(message.Subject);
        email["to"]?[0]?["address"]?.GetValue<string>().Should().Be(message.To);
        email["html"]?.GetValue<string>().Should().Contain("MailKit body");
    }
}
