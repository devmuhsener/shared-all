using System.Data.Common;
using Npgsql;
using Respawn;
using Shared.DevContainers;

namespace Shared.TestKit.Database;

public sealed class PostgresTestDatabaseFixture
{
    private readonly PostgresTestContainer _postgres;
    private readonly IReadOnlyList<string> _schemas;
    private readonly Func<DbConnection, Task>? _additionalCleanup;
    private DbConnection? _connection;
    private Respawner? _respawner;

    public PostgresTestDatabaseFixture(
        string databaseName,
        IEnumerable<string> schemas,
        Func<DbConnection, Task>? additionalCleanup = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);
        _postgres = new PostgresTestContainer(databaseName);
        _schemas = schemas?.Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
            ?? throw new ArgumentNullException(nameof(schemas));
        _additionalCleanup = additionalCleanup;
    }

    public string ConnectionString => _postgres.ConnectionString;
    public DbConnection Connection => _connection ?? throw new InvalidOperationException("Database fixture is not initialized.");

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        _connection = new NpgsqlConnection(ConnectionString);
        await _connection.OpenAsync();
    }

    public async Task InitializeRespawnerAsync(IEnumerable<string>? tablesToIgnore = null)
    {
        _respawner = await Respawner.CreateAsync(Connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            SchemasToInclude = _schemas.ToArray(),
            TablesToIgnore = tablesToIgnore?.Select(table => new Respawn.Graph.Table(table)).ToArray()
                ?? [new Respawn.Graph.Table("__EFMigrationsHistory")]
        });
    }

    public async Task ResetDatabaseAsync()
    {
        if (_respawner is not null)
        {
            await _respawner.ResetAsync(Connection);
        }

        if (_additionalCleanup is not null)
        {
            await _additionalCleanup(Connection);
        }
    }

    public async Task DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }

        await _postgres.DisposeAsync();
    }
}
