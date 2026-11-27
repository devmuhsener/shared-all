using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Shared.Core;
using Shared.Emails;
using Shared.Emails.Wolverine;
using Shared.TestKit.Database;
using Shared.TestKit.Mail;
using Shared.Wolverine;

namespace Shared.Emails.Tests.Integration;

public sealed class SharedEmailsHostFixture : IAsyncLifetime
{
    private readonly PostgresTestDatabaseFixture _database = new(
        databaseName: "shared_email_tests",
        schemas: ["wolverine"],
        additionalCleanup: CleanupWolverineEnvelopesAsync);

    private IHost? _queueHost;
    private IHost? _mailKitHost;

    public MailDevFixture MailDev { get; } = new();
    public SpyEmailSender SpyEmailSender { get; } = new();

    public IHost QueueHost => _queueHost
        ?? throw new InvalidOperationException("Queue host is not initialized.");

    public IHost MailKitHost => _mailKitHost
        ?? throw new InvalidOperationException("MailKit host is not initialized.");

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_database.InitializeAsync(), MailDev.InitializeAsync());

        _queueHost = BuildQueueHost();
        _mailKitHost = BuildMailKitHost();

        await Task.WhenAll(_queueHost.StartAsync(), _mailKitHost.StartAsync());
        await _database.InitializeRespawnerAsync();
    }

    public async Task ResetAsync()
    {
        SpyEmailSender.Clear();
        await Task.WhenAll(_database.ResetDatabaseAsync(), MailDev.ClearAllEmailsAsync());
    }

    public async Task DisposeAsync()
    {
        if (_queueHost is not null)
        {
            await _queueHost.StopAsync();
            _queueHost.Dispose();
        }

        if (_mailKitHost is not null)
        {
            await _mailKitHost.StopAsync();
            _mailKitHost.Dispose();
        }

        await Task.WhenAll(_database.DisposeAsync(), MailDev.DisposeAsync());
    }

    private IHost BuildQueueHost()
    {
        return BuildBaseHost()
            .ConfigureServices((context, services) =>
            {
                services.AddSharedCoreModule();
                services.AddSharedWolverine();
                services.AddSharedEmailsCore(context.Configuration)
                    .UseWolverineEmailQueue();
                services.Replace(ServiceDescriptor.Singleton<IEmailSender>(SpyEmailSender));
            })
            .UseSharedWolverine(
                connectionString: _database.ConnectionString,
                soloMode: true,
                assemblies: typeof(WolverineEmailHandler).Assembly)
            .Build();
    }

    private IHost BuildMailKitHost()
    {
        return BuildBaseHost()
            .ConfigureServices((context, services) => services.AddSharedEmailsCore(context.Configuration).UseInMemoryEmailQueue())
            .Build();
    }

    private IHostBuilder BuildBaseHost()
    {
        return Host.CreateDefaultBuilder()
            .ConfigureAppConfiguration(builder => builder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Mail:Host"] = MailDev.Host,
                ["Mail:Port"] = MailDev.SmtpPort.ToString(),
                ["Mail:UseSsl"] = "false",
                ["Mail:SenderEmail"] = "noreply@stageup.test",
                ["Mail:SenderName"] = "StageUp Test"
            }));
    }

    private static async Task CleanupWolverineEnvelopesAsync(System.Data.Common.DbConnection connection)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            TRUNCATE TABLE wolverine.wolverine_incoming_envelopes CASCADE;
            TRUNCATE TABLE wolverine.wolverine_outgoing_envelopes CASCADE;
            """;

        try
        {
            await command.ExecuteNonQueryAsync();
        }
        catch (Npgsql.NpgsqlException)
        {
            // Storage may not exist during teardown.
        }
    }
}

public sealed class SpyEmailSender : IEmailSender
{
    private readonly System.Collections.Concurrent.ConcurrentBag<EmailMessage> _sentEmails = [];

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
        _sentEmails.Add(message);
        return Task.CompletedTask;
    }

    public void Clear()
    {
        while (_sentEmails.TryTake(out _))
        {
        }
    }
}
