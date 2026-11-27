using System.Text.Json.Nodes;
using System.Net.Http.Json;
using Shared.DevContainers;

namespace Shared.TestKit.Mail;

public sealed class MailDevFixture
{
    private readonly MailDevTestContainer _container;
    private HttpClient? _client;

    public MailDevFixture()
    {
        _container = new MailDevTestContainer();
    }

    public string Host => _container.Host;
    public int SmtpPort => _container.MappedSmtpPort;
    public int WebPort => _container.MappedWebPort;
    public Uri ApiUrl => new(_container.WebUiUrl);

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        _client = new HttpClient { BaseAddress = ApiUrl };
    }

    public async Task<JsonArray> GetAllEmailsAsync()
    {
        EnsureInitialized();
        var emails = await _client!.GetFromJsonAsync<JsonArray>("email");
        return emails ?? [];
    }

    public async Task<JsonObject?> GetLatestEmailAsync()
    {
        var emails = await GetAllEmailsAsync();
        return emails.LastOrDefault()?.AsObject();
    }

    public async Task<JsonObject?> WaitForEmailAsync(
        string recipient,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(timeout ?? TimeSpan.FromSeconds(10));

        try
        {
            while (true)
            {
                var emails = await GetAllEmailsAsync();
                var email = emails.FirstOrDefault(item =>
                    string.Equals(
                        item?["to"]?[0]?["address"]?.GetValue<string>(),
                        recipient,
                        StringComparison.OrdinalIgnoreCase));

                if (email is not null)
                {
                    return email.AsObject();
                }

                await Task.Delay(200, timeoutCts.Token);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    public async Task ClearAllEmailsAsync()
    {
        EnsureInitialized();
        using var response = await _client!.DeleteAsync("email/all");
        response.EnsureSuccessStatusCode();
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        await _container.DisposeAsync();
    }

    private void EnsureInitialized()
    {
        if (_client is null)
        {
            throw new InvalidOperationException("MailDev fixture is not initialized.");
        }
    }
}
