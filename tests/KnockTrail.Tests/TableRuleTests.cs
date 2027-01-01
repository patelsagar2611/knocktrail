namespace KnockTrail.Tests;

/// <summary>Rules that every table must follow. They also check tables that are added later.</summary>
public sealed class TableRuleTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>
{
    [Fact]
    public async Task Every_ops_key_and_index_starts_with_the_company()
    {
        // PostgreSQL makes an index for every primary key and unique rule, so this covers those too.
        var broken = await Read("""
            select indexrelid::regclass::text
            from pg_index
            join pg_class on pg_class.oid = indrelid
            join pg_attribute on attrelid = indrelid and attnum = indkey[0]
            where relnamespace = 'ops'::regnamespace and attname <> 'tenant_id'
            """);

        Assert.Empty(broken);
    }

    [Fact]
    public async Task Every_ops_table_has_a_key_and_belongs_to_a_company()
    {
        var broken = await Read("""
            select pg_class.oid::regclass::text
            from pg_class
            where relnamespace = 'ops'::regnamespace and relkind = 'r'
              and not (
                exists (select from pg_constraint where conrelid = pg_class.oid and contype = 'p')
                and exists (select from pg_constraint
                            where conrelid = pg_class.oid and confrelid = 'core.tenants'::regclass))
            """);

        Assert.Empty(broken);
    }

    [Fact]
    public async Task Every_link_between_ops_tables_includes_the_company()
    {
        // PostgreSQL ignores row-level security when it checks a foreign key.
        // Without the company in the key, a row could point to a row of another company.
        var broken = await Read("""
            select conname::text
            from pg_constraint
            join pg_class parent on parent.oid = confrelid
            join pg_attribute on attrelid = conrelid and attnum = conkey[1]
            where contype = 'f' and connamespace = 'ops'::regnamespace
              and parent.relnamespace = 'ops'::regnamespace and attname <> 'tenant_id'
            """);

        Assert.Empty(broken);
    }

    [Fact]
    public async Task Deleting_a_row_never_deletes_other_rows()
    {
        // 'r' and 'a' both refuse the delete while other rows still point to this one.
        var broken = await Read("""
            select conname::text from pg_constraint
            where contype = 'f' and connamespace::regnamespace::text in ('core', 'ops')
              and confdeltype not in ('r', 'a')
            """);

        Assert.Empty(broken);
    }

    [Fact]
    public async Task Every_link_to_a_big_table_has_an_index()
    {
        // Without one, deleting a company reads the whole table again for each deleted row.
        // The tables in the last line stay so small that an index does not help.
        var broken = await Read("""
            select conname::text
            from pg_constraint
            where contype = 'f' and connamespace = 'ops'::regnamespace
              and not exists (
                select from pg_index
                where indrelid = conrelid and indkey[0] = conkey[1] and indkey[1] = any (conkey))
              and confrelid::regclass::text not in ('core.tenants', 'core.cities', 'ops.product_categories',
                'ops.products', 'ops.warehouses', 'ops.production_lines', 'ops.return_reasons')
            """);

        Assert.Empty(broken);
    }

    [Fact]
    public async Task Money_is_exact_and_has_two_decimals()
    {
        var broken = await Read("""
            select table_name || '.' || column_name
            from information_schema.columns
            where table_schema in ('core', 'ops')
              and (data_type in ('real', 'double precision', 'money')
                or data_type = 'numeric' and (numeric_precision, numeric_scale) is distinct from (14, 2))
            """);
        var money = await Read("""
            select table_name || '.' || column_name
            from information_schema.columns
            where table_schema in ('core', 'ops') and data_type = 'numeric'
            """);

        Assert.Empty(broken);
        Assert.Contains("invoices.total_amount", money);
    }

    [Fact]
    public async Task Only_these_columns_may_be_empty()
    {
        var optional = await Read("""
            select table_name || '.' || column_name
            from information_schema.columns
            where table_schema in ('core', 'ops') and is_nullable = 'YES'
            order by 1
            """);

        Assert.Equal(
            [
                "batches.finished_on", "dispatches.delivered_on", "orders.cancelled_on",
                "returns.reason_id", "returns.settled_on", "returns.settlement",
            ],
            optional);
    }

    private Task<List<string>> Read(string sql) => TestDatabase.ReadListAsync(database.ConnectionString, sql);
}
