using Npgsql;

namespace KnockTrail.Tests;

/// <summary>A tiny company with at least one row in every table.</summary>
public static class TestCompany
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    public static async Task<long> AddAsync(string connectionString, string name)
    {
        await using var connection = await TestDatabase.OpenAsync(connectionString);

        await using var addTenant = new NpgsqlCommand(
            "insert into core.tenants (name, is_demo, business_date) values (@name, true, '2026-12-28') returning id",
            connection);
        addTenant.Parameters.AddWithValue("name", name);
        var tenantId = (long)(await addTenant.ExecuteScalarAsync(Cancel))!;

        await using var addRows = new NpgsqlCommand(Rows, connection);
        addRows.Parameters.AddWithValue("t", tenantId);
        await addRows.ExecuteNonQueryAsync(Cancel);

        return tenantId;
    }

    // Order 1: dealer 1 buys fans and pumps. Order 2: dealer 2 buys fans from the same batch.
    private const string Rows = """
        insert into core.cities (id, name, state, region) values (1, 'Nagpur', 'Maharashtra', 'west')
            on conflict do nothing;

        insert into ops.product_categories (tenant_id, id, name) values (@t, 1, 'Fan'), (@t, 2, 'Pump');
        insert into ops.products (tenant_id, id, sku, name, category_id, dealer_price, unit_cost, launched_on) values
            (@t, 1, 'FAN-1', 'Ceiling fan', 1, 1849.50, 1200, '2024-01-01'),
            (@t, 2, 'PUMP-1', 'Water pump', 2, 5000, 3800, '2024-01-01');
        insert into ops.warehouses (tenant_id, id, name, city_id) values (@t, 1, 'Main', 1);
        insert into ops.dealers
            (tenant_id, id, code, name, city_id, size_band, joined_on, credit_limit, credit_days) values
            (@t, 1, 'D-1', 'Patel Traders', 1, 'large', '2020-01-01', 500000, 45),
            (@t, 2, 'D-2', 'Patel Traders', 1, 'small', '2020-01-01', 100000, 45);
        insert into ops.sales_targets (tenant_id, month, region, amount) values (@t, '2026-10-01', 'west', 1000000);

        insert into ops.production_lines (tenant_id, id, name) values (@t, 1, 'Line 1');
        insert into ops.production_plans (tenant_id, plan_date, line_id, shift, product_id, planned_units) values
            (@t, '2026-10-01', 1, 'day', 1, 200);
        insert into ops.batches
            (tenant_id, id, batch_no, product_id, line_id, shift, started_on, finished_on, part_lot) values
            (@t, 1, 'CF-1', 1, 1, 'day', '2026-10-01', '2026-10-08', 'K-1'),
            (@t, 2, 'CF-2', 1, 1, 'day', '2026-10-09', null, 'K-2'),
            (@t, 3, 'WP-1', 2, 1, 'night', '2026-10-01', '2026-10-08', 'K-3');
        insert into ops.production_runs (tenant_id, batch_id, run_date, good_units, rejected_units) values
            (@t, 1, '2026-10-01', 196, 4);
        insert into ops.inspections (tenant_id, id, batch_id, checked_on, sample_units, failed_units) values
            (@t, 1, 1, '2026-10-01', 20, 1);
        insert into ops.stock_daily (tenant_id, day, warehouse_id, product_id, closing_units) values
            (@t, '2026-10-01', 1, 1, 196);

        insert into ops.orders (tenant_id, id, order_no, dealer_id, ordered_on, promised_on, cancelled_on) values
            (@t, 1, 'SO-1', 1, '2026-10-10', '2026-10-20', null),
            (@t, 2, 'SO-2', 2, '2026-10-10', '2026-10-20', null);
        insert into ops.order_lines (tenant_id, id, order_id, product_id, units, unit_price) values
            (@t, 1, 1, 1, 5, 1849.50),
            (@t, 2, 1, 2, 2, 5000),
            (@t, 3, 2, 1, 4, 1849.50);
        insert into ops.dispatches
            (tenant_id, id, order_id, dealer_id, warehouse_id, dispatched_on, delivered_on) values
            (@t, 1, 1, 1, 1, '2026-10-12', '2026-10-14'),
            (@t, 2, 2, 2, 1, '2026-10-12', null);
        insert into ops.dispatch_lines
            (tenant_id, id, dispatch_id, order_id, dealer_id, order_line_id, product_id, batch_id, units) values
            (@t, 1, 1, 1, 1, 1, 1, 1, 5),
            (@t, 2, 1, 1, 1, 2, 2, 3, 2),
            (@t, 3, 2, 2, 2, 3, 1, 1, 4);

        -- Dispatch 1 has two invoices, one for the fans and one for the pumps.
        -- The goods of dispatch 2 are not billed yet.
        insert into ops.invoices
            (tenant_id, id, invoice_no, dispatch_id, dealer_id, invoiced_on, due_on,
             taxable_amount, gst_amount, round_off) values
            (@t, 1, 'INV-1', 1, 1, '2026-10-12', '2026-11-26', 9247.50, 1664.55, -0.05),
            (@t, 2, 'INV-2', 1, 1, '2026-10-12', '2026-11-26', 10000, 1800, 0);
        insert into ops.invoice_lines (tenant_id, dispatch_line_id, dispatch_id, invoice_id, taxable_amount) values
            (@t, 1, 1, 1, 9247.50),
            (@t, 2, 1, 2, 10000);
        insert into ops.payments (tenant_id, id, dealer_id, paid_on, amount) values
            (@t, 1, 1, '2026-11-20', 10912),
            (@t, 2, 2, '2026-11-20', 5000);
        insert into ops.payment_allocations (tenant_id, payment_id, invoice_id, dealer_id, amount) values
            (@t, 1, 1, 1, 10912);

        insert into ops.return_reasons (tenant_id, id, name) values (@t, 1, 'Noise');
        insert into ops.returns
            (tenant_id, id, dispatch_line_id, batch_id, dealer_id, returned_on, units, reason_id,
             settled_on, settlement, replacement_cost, freight_cost, handling_cost) values
            (@t, 1, 1, 1, 1, '2026-11-25', 1, 1, '2026-12-01', 'credited', 0, 100, 50),
            (@t, 2, 3, 1, 2, '2026-11-25', 1, null, null, null, 0, 0, 0);
        insert into ops.credit_notes
            (tenant_id, id, return_id, dealer_id, issued_on, taxable_amount, gst_amount, round_off) values
            (@t, 1, 1, 1, '2026-12-01', 1849.50, 332.91, -0.41);
        insert into ops.credit_note_allocations (tenant_id, credit_note_id, invoice_id, dealer_id, amount) values
            (@t, 1, 2, 1, 2182);
        """;
}
