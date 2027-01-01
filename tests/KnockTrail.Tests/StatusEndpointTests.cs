using System.Net;
using System.Net.Http.Json;
using KnockTrail.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace KnockTrail.Tests;

public sealed class StatusEndpointTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Returns_the_version_and_time_from_the_database()
    {
        await using var app = StartApp(postgres.ConnectionString);
        using var browser = app.CreateClient();

        var before = await ReadDatabaseClock();
        var status = await browser.GetFromJsonAsync<DatabaseStatus>("/api/status", Cancel);
        var after = await ReadDatabaseClock();

        Assert.NotNull(status);
        Assert.StartsWith("17.", status.Version);
        Assert.InRange(status.Time, before, after);
    }

    [Fact]
    public async Task Returns_503_without_connection_details_when_the_database_is_down()
    {
        // Nothing listens on port 1, so the connection is refused.
        await using var app = StartApp(
            "Host=127.0.0.1;Port=1;Database=secret-database;Username=secret-user;Password=secret-password;Timeout=2");
        using var browser = app.CreateClient();

        using var response = await browser.GetAsync("/api/status", Cancel);
        var body = await response.Content.ReadAsStringAsync(Cancel);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("The database is not available", body);
        Assert.DoesNotContain("secret", body);
        Assert.DoesNotContain("127.0.0.1", body);
    }

    /// <summary>Runs the real API in memory, connected to the given database.</summary>
    private static WebApplicationFactory<Program> StartApp(string connectionString) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
            host.UseSetting("ConnectionStrings:KnockTrail", connectionString));

    private async Task<DateTimeOffset> ReadDatabaseClock()
    {
        await using var connection = new NpgsqlConnection(postgres.ConnectionString);
        await connection.OpenAsync(Cancel);
        await using var command = new NpgsqlCommand("select now()", connection);
        await using var reader = await command.ExecuteReaderAsync(Cancel);
        await reader.ReadAsync(Cancel);
        return reader.GetFieldValue<DateTimeOffset>(0);
    }
}
