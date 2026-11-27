using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using Shared.TestKit.Extensions;
using Xunit.Abstractions;

namespace Shared.Emails.Tests.Integration;

[Collection(SharedEmailsIntegrationCollection.Name)]
public abstract class SharedEmailsIntegrationTestBase(
    SharedEmailsHostFixture fixture,
    ITestOutputHelper output) : IAsyncLifetime
{
    protected SharedEmailsHostFixture Fixture { get; } = fixture;
    protected ITestOutputHelper Output { get; } = output;
    protected IServiceProvider QueueServices => Fixture.QueueHost.Services;
    protected IServiceProvider MailKitServices => Fixture.MailKitHost.Services;
    protected Shared.TestKit.Mail.MailDevFixture MailDev => Fixture.MailDev;

    public Task InitializeAsync() => Fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    protected Task ExecuteInQueueScopeAsync<TService>(Func<TService, Task> action)
        where TService : notnull => QueueServices.ExecuteInScopeAsync(action);

    protected Task<TResult> ExecuteInQueueScopeAsync<TService, TResult>(Func<TService, Task<TResult>> action)
        where TService : notnull => QueueServices.ExecuteInScopeAsync(action);

    protected Task ExecuteInMailKitScopeAsync<TService>(Func<TService, Task> action)
        where TService : notnull => MailKitServices.ExecuteInScopeAsync(action);
}
