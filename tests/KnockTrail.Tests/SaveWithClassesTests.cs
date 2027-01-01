using KnockTrail.Data.Tables;
using Microsoft.EntityFrameworkCore;

namespace KnockTrail.Tests;

/// <summary>Saves rows through the C# classes, to check that they match the tables.</summary>
public sealed class SaveWithClassesTests(MigratedDatabaseFixture database) : IClassFixture<MigratedDatabaseFixture>
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_database_numbers_a_new_company()
    {
        await using var db = TestDatabase.CreateContext(database.ConnectionString);
        await using var transaction = await db.Database.BeginTransactionAsync(Cancel);

        var tenant = new Tenant { Name = "Company C", IsDemo = true, BusinessDate = new DateOnly(2026, 12, 28) };
        db.Add(tenant);
        await db.SaveChangesAsync(Cancel);

        Assert.True(tenant.Id > database.CompanyB);
        Assert.NotEqual(default, tenant.CreatedAt);
    }

    [Fact]
    public async Task The_database_calculates_the_invoice_total()
    {
        await using var db = TestDatabase.CreateContext(database.ConnectionString);
        await using var transaction = await db.Database.BeginTransactionAsync(Cancel);

        var invoice = new Invoice
        {
            TenantId = database.CompanyA,
            Id = 9,
            InvoiceNo = "INV-9",
            DispatchId = 1,
            DealerId = 1,
            InvoicedOn = new DateOnly(2026, 10, 12),
            DueOn = new DateOnly(2026, 11, 26),
            TaxableAmount = 9247.50m,
            GstAmount = 1664.55m,
            RoundOff = -0.05m,
        };
        db.Add(invoice);
        await db.SaveChangesAsync(Cancel);

        Assert.Equal(10912.00m, invoice.TotalAmount);
    }

    [Fact]
    public async Task Every_class_can_be_read_from_its_table()
    {
        await using var db = TestDatabase.CreateContext(database.ConnectionString);

        Assert.Equal("west", (await db.Set<City>().FirstAsync(Cancel)).Region);
        Assert.Empty(await db.Set<DemoSlot>().ToListAsync(Cancel));
        Assert.Equal(4, await Count<ProductCategory>());
        Assert.Equal(4, await Count<Product>());
        Assert.Equal(2, await Count<Warehouse>());
        Assert.Equal(4, await Count<Dealer>());
        Assert.Equal(2, await Count<SalesTarget>());
        Assert.Equal(2, await Count<ProductionLine>());
        Assert.Equal(2, await Count<ProductionPlan>());
        Assert.Equal(6, await Count<Batch>());
        Assert.Equal(2, await Count<ProductionRun>());
        Assert.Equal(2, await Count<Inspection>());
        Assert.Equal(2, await Count<StockDay>());
        Assert.Equal(4, await Count<Order>());
        Assert.Equal(6, await Count<OrderLine>());
        Assert.Equal(4, await Count<Dispatch>());
        Assert.Equal(6, await Count<DispatchLine>());
        Assert.Equal(4, await Count<Invoice>());
        Assert.Equal(4, await Count<InvoiceLine>());
        Assert.Equal(4, await Count<Payment>());
        Assert.Equal(2, await Count<PaymentAllocation>());
        Assert.Equal(2, await Count<ReturnReason>());
        Assert.Equal(4, await Count<Return>());
        Assert.Equal(2, await Count<CreditNote>());
        Assert.Equal(2, await Count<CreditNoteAllocation>());

        // Loads whole rows, so every column must fit its property.
        async Task<int> Count<TRow>() where TRow : TenantRow =>
            (await db.Set<TRow>().AsNoTracking().ToListAsync(Cancel)).Count;
    }
}
