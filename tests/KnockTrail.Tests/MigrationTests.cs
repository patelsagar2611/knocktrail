using Microsoft.EntityFrameworkCore;

namespace KnockTrail.Tests;

public sealed class MigrationTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Builds_every_table_in_an_empty_database()
    {
        var database = await TestDatabase.CreateEmptyAsync(postgres.ConnectionString, "all_tables");

        await TestDatabase.MigrateAsync(database);

        string[] expected =
        [
            "core.cities", "core.demo_slots", "core.tenants",
            "ops.batches", "ops.credit_note_allocations", "ops.credit_notes", "ops.dealers",
            "ops.dispatch_lines", "ops.dispatches", "ops.inspections", "ops.invoice_lines", "ops.invoices",
            "ops.order_lines", "ops.orders", "ops.payment_allocations", "ops.payments",
            "ops.product_categories", "ops.production_lines", "ops.production_plans", "ops.production_runs",
            "ops.products", "ops.return_reasons", "ops.returns", "ops.sales_targets", "ops.stock_daily",
            "ops.warehouses",
        ];
        Assert.Equal(expected, await ReadTables(database));
    }

    [Fact]
    public async Task Two_empty_databases_get_the_same_tables()
    {
        var first = await TestDatabase.CreateEmptyAsync(postgres.ConnectionString, "first_build");
        var second = await TestDatabase.CreateEmptyAsync(postgres.ConnectionString, "second_build");

        await TestDatabase.MigrateAsync(first);
        await TestDatabase.MigrateAsync(second);

        var description = await Describe(first);
        Assert.NotEmpty(description);
        Assert.Equal(description, await Describe(second));
    }

    [Fact]
    public async Task A_second_run_changes_nothing()
    {
        var database = await TestDatabase.CreateEmptyAsync(postgres.ConnectionString, "run_twice");
        await TestDatabase.MigrateAsync(database);
        var before = await Describe(database);

        await TestDatabase.MigrateAsync(database);

        Assert.NotEmpty(before);
        Assert.Equal(before, await Describe(database));
    }

    [Fact]
    public async Task The_classes_have_no_change_without_a_migration()
    {
        await using var db = TestDatabase.CreateContext(postgres.ConnectionString);

        Assert.NotEmpty(db.Database.GetMigrations());
        Assert.False(db.Database.HasPendingModelChanges());
    }

    private static Task<List<string>> ReadTables(string database) => TestDatabase.ReadListAsync(database, """
        select schemaname || '.' || tablename from pg_tables
        where schemaname in ('core', 'ops')
        order by 1
        """);

    /// <summary>Every column, key, check and index, as one sorted list of text.</summary>
    private static Task<List<string>> Describe(string database) => TestDatabase.ReadListAsync(database, """
        select line from (
            select concat_ws(' ', table_schema, table_name, column_name, data_type, numeric_precision,
                             numeric_scale, is_nullable, column_default, generation_expression) as line
            from information_schema.columns where table_schema in ('core', 'ops')
            union all
            select concat_ws(' ', conrelid::regclass, conname, pg_get_constraintdef(oid))
            from pg_constraint where connamespace::regnamespace::text in ('core', 'ops')
            union all
            select indexdef from pg_indexes where schemaname in ('core', 'ops')
        ) as everything
        order by line
        """);
}
