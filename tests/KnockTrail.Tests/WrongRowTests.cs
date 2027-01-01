using Npgsql;

namespace KnockTrail.Tests;

/// <summary>
/// Writes wrong rows on purpose. The database itself must refuse each one.
/// Each test names the rule that must stop it. The values are in the column order of the table.
/// </summary>
public sealed class WrongRowTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Theory]
    // Both rows exist, but they do not belong together.
    [InlineData("dispatch_goes_to_dealer_who_ordered", "insert into ops.dispatches values (@a, 9, 1, 2, 1, '2026-10-12', null)")]
    [InlineData("dispatch_line_matches_dispatch", "insert into ops.dispatch_lines values (@a, 9, 1, 2, 2, 3, 1, 1, 1)")]
    [InlineData("dispatch_line_matches_order_line", "insert into ops.dispatch_lines values (@a, 9, 1, 1, 1, 3, 1, 1, 1)")]
    [InlineData("dispatch_line_matches_batch", "insert into ops.dispatch_lines values (@a, 9, 1, 1, 1, 1, 1, 3, 1)")]
    [InlineData("invoice_goes_to_dealer_who_got_goods", "insert into ops.invoices values (@a, 9, 'INV-9', 1, 2, '2026-10-12', '2026-11-26', 1, 0, 0)")]
    [InlineData("invoice_line_matches_invoice", "insert into ops.invoice_lines values (@a, 3, 2, 1, 100)")]
    [InlineData("invoice_line_matches_dispatch_line", "insert into ops.invoice_lines values (@a, 3, 1, 1, 100)")]
    [InlineData("allocation_matches_invoice", "insert into ops.payment_allocations values (@a, 2, 1, 2, 100)")]
    [InlineData("allocation_matches_payment", "insert into ops.payment_allocations values (@a, 2, 1, 1, 100)")]
    [InlineData("return_matches_dispatch_line", "insert into ops.returns values (@a, 9, 1, 2, 1, '2026-11-25', 1, null, null, null, 0, 0, 0)")]
    [InlineData("credit_note_matches_return", "insert into ops.credit_notes values (@a, 9, 2, 1, '2026-12-01', 1, 0, 0)")]
    [InlineData("credit_allocation_matches_credit_note", "insert into ops.credit_note_allocations values (@a, 1, 1, 2, 1)")]
    [InlineData("credit_allocation_matches_invoice", "insert into ops.invoices values (@a, 9, 'INV-9', 2, 2, '2026-10-12', '2026-11-26', 1, 0, 0); insert into ops.credit_note_allocations values (@a, 1, 9, 1, 1)")]
    [InlineData("demo_slot_needs_demo_company", "insert into core.tenants (name, is_demo, business_date) values ('Real client', false, '2026-12-28'); insert into core.demo_slots values ('x', (select max(id) from core.tenants), true, 's', 1, now())")]
    public Task Refuses_rows_that_do_not_belong_together(string rule, string sql) => AssertRefused(rule, sql);

    [Theory]
    [InlineData("pk_production_plans", "insert into ops.production_plans values (@a, '2026-10-01', 1, 'day', 1, 200)")]
    [InlineData("pk_production_runs", "insert into ops.production_runs values (@a, 1, '2026-10-01', 196, 4)")]
    [InlineData("pk_invoice_lines", "insert into ops.invoice_lines values (@a, 1, 1, 2, 100)")]
    [InlineData("ix_credit_notes_tenant_id_return_id", "insert into ops.credit_notes values (@a, 9, 1, 1, '2026-12-01', 1, 0, 0)")]
    [InlineData("ix_orders_tenant_id_order_no", "insert into ops.orders values (@a, 9, 'SO-1', 1, '2026-10-10', '2026-10-20', null)")]
    [InlineData("ix_batches_tenant_id_batch_no", "insert into ops.batches values (@a, 9, 'CF-1', 1, 1, 'day', '2026-10-01', null, 'K-1')")]
    public Task Refuses_the_same_thing_twice(string rule, string sql) => AssertRefused(rule, sql);

    [Theory]
    [InlineData("shift_is_known", "insert into ops.batches values (@a, 9, 'CF-9', 1, 1, 'Night', '2026-10-01', null, 'K-1')")]
    [InlineData("closing_units_not_negative", "insert into ops.stock_daily values (@a, '2026-10-02', 1, 1, -1)")]
    [InlineData("units_positive", "insert into ops.order_lines values (@a, 9, 1, 1, 0, 100)")]
    [InlineData("round_off_under_one_rupee", "insert into ops.invoices values (@a, 9, 'INV-9', 1, 1, '2026-10-12', '2026-11-26', 1, 0, 5)")]
    [InlineData("due_after_invoiced", "insert into ops.invoices values (@a, 9, 'INV-9', 1, 1, '2026-10-12', '2026-10-11', 1, 0, 0)")]
    [InlineData("settled_says_how", "insert into ops.returns values (@a, 9, 1, 1, 1, '2026-11-25', 1, null, '2026-12-01', null, 0, 0, 0)")]
    [InlineData("month_is_first_day", "insert into ops.sales_targets values (@a, '2026-10-15', 'west', 1)")]
    public Task Refuses_values_that_make_no_sense(string rule, string sql) => AssertRefused(rule, sql);

    [Fact]
    public async Task Refuses_a_dealer_of_another_company()
    {
        // Dealer 77 exists, but only in company B.
        const string addDealerToB = """
            insert into ops.dealers values (@b, 77, 'D-77', 'Only in B', 1, 'small', '2020-01-01', 1, 1);
            """;

        await AssertRefused(
            "fk_orders_dealers_tenant_id_dealer_id",
            addDealerToB + "insert into ops.orders values (@a, 9, 'SO-9', 77, '2026-10-10', '2026-10-20', null)");
    }

    [Fact]
    public async Task Refuses_to_delete_a_company_that_still_has_rows()
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => Run("delete from core.tenants where id = @a"));

        Assert.Equal(PostgresErrorCodes.RestrictViolation, error.SqlState);
    }

    [Fact]
    public async Task Two_companies_can_use_the_same_ids_and_numbers()
    {
        var companies = await TestDatabase.ReadListAsync(database.ConnectionString, """
            select tenant_id::text from ops.batches where id = 1 and batch_no = 'CF-1' order by tenant_id
            """);

        Assert.Equal([$"{database.CompanyA}", $"{database.CompanyB}"], companies);
    }

    private async Task AssertRefused(string rule, string sql)
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => Run(sql));

        Assert.Equal(rule, error.ConstraintName);
    }

    /// <summary>Runs the SQL and then undoes it, so that one test cannot disturb another.</summary>
    private async Task Run(string sql)
    {
        await using var connection = await TestDatabase.OpenAsync(database.ConnectionString);
        await using var transaction = await connection.BeginTransactionAsync(Cancel);
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        if (sql.Contains("@a")) command.Parameters.AddWithValue("a", database.CompanyA);
        if (sql.Contains("@b")) command.Parameters.AddWithValue("b", database.CompanyB);

        await command.ExecuteNonQueryAsync(Cancel);
        await transaction.RollbackAsync(Cancel);
    }
}
