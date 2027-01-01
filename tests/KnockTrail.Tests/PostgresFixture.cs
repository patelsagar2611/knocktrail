using Testcontainers.PostgreSql;

namespace KnockTrail.Tests;

/// <summary>Starts an empty PostgreSQL in Docker before the tests, and removes it afterwards.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18").Build();

    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}
