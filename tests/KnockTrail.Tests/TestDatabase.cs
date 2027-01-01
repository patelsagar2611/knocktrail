using KnockTrail.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace KnockTrail.Tests;

/// <summary>Short helpers for tests that talk to PostgreSQL directly.</summary>
public static class TestDatabase
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    /// <summary>Creates a new, empty database on the same server and returns its address.</summary>
    public static async Task<string> CreateEmptyAsync(string serverConnectionString, string name)
    {
        await using var connection = await OpenAsync(serverConnectionString);
        await using var command = new NpgsqlCommand($"create database {name}", connection);
        await command.ExecuteNonQueryAsync(Cancel);

        return new NpgsqlConnectionStringBuilder(serverConnectionString) { Database = name }.ConnectionString;
    }

    public static KnockTrailDbContext CreateContext(string connectionString) =>
        new(new DbContextOptionsBuilder<KnockTrailDbContext>().UseNpgsql(connectionString).Options);

    public static async Task MigrateAsync(string connectionString)
    {
        await using var db = CreateContext(connectionString);
        await db.Database.MigrateAsync(Cancel);
    }

    public static async Task<NpgsqlConnection> OpenAsync(string connectionString)
    {
        var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(Cancel);
        return connection;
    }

    /// <summary>Runs a query and returns the first column of every row as text.</summary>
    public static async Task<List<string>> ReadListAsync(string connectionString, string sql)
    {
        await using var connection = await OpenAsync(connectionString);
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(Cancel);

        var rows = new List<string>();
        while (await reader.ReadAsync(Cancel))
        {
            rows.Add(reader.GetString(0));
        }

        return rows;
    }
}
