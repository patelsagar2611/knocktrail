namespace KnockTrail.Tests;

/// <summary>A PostgreSQL that already has all tables, and the rows of two companies.</summary>
public sealed class MigratedDatabaseFixture : IAsyncLifetime
{
    private readonly PostgresFixture _postgres = new();

    public string ConnectionString => _postgres.ConnectionString;

    public long CompanyA { get; private set; }

    public long CompanyB { get; private set; }

    public async ValueTask InitializeAsync()
    {
        await _postgres.InitializeAsync();
        await TestDatabase.MigrateAsync(ConnectionString);

        // Both companies get exactly the same rows, with the same IDs and the same numbers.
        CompanyA = await TestCompany.AddAsync(ConnectionString, "Company A");
        CompanyB = await TestCompany.AddAsync(ConnectionString, "Company B");
    }

    public ValueTask DisposeAsync() => _postgres.DisposeAsync();
}
