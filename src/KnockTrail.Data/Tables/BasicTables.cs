using Microsoft.EntityFrameworkCore;

namespace KnockTrail.Data.Tables;

/// <summary>Such as Fan or Pump. Each company has its own list.</summary>
public sealed class ProductCategory : TenantRow
{
    public required long Id { get; init; }
    public required string Name { get; init; }
}

public sealed class Product : TenantRow
{
    public required long Id { get; init; }
    public required string Sku { get; init; }
    public required string Name { get; init; }
    public required long CategoryId { get; init; }
    public required decimal DealerPrice { get; init; }
    public required decimal UnitCost { get; init; }
    public required DateOnly LaunchedOn { get; init; }
}

public sealed class Warehouse : TenantRow
{
    public required long Id { get; init; }
    public required string Name { get; init; }
    public required long CityId { get; init; }
}

public sealed class Dealer : TenantRow
{
    public required long Id { get; init; }
    public required string Code { get; init; }

    /// <summary>Two dealers may have the same name. The code is what tells them apart.</summary>
    public required string Name { get; init; }
    public required long CityId { get; init; }
    public required string SizeBand { get; init; }
    public required DateOnly JoinedOn { get; init; }
    public required decimal CreditLimit { get; init; }
    public required int CreditDays { get; init; }
}

public sealed class SalesTarget : TenantRow
{
    /// <summary>The first day of the month.</summary>
    public required DateOnly Month { get; init; }
    public required string Region { get; init; }
    public required decimal Amount { get; init; }
}

internal static class BasicTables
{
    public static void AddBasicTables(this ModelBuilder model)
    {
        model.Entity<ProductCategory>(entity =>
        {
            entity.ToTable("product_categories", "ops");
            entity.HasKey(category => new { category.TenantId, category.Id });
            entity.HasIndex(category => new { category.TenantId, category.Name }).IsUnique();
        });

        model.Entity<Product>(entity =>
        {
            entity.ToTable("products", "ops", table =>
            {
                table.HasCheckConstraint("dealer_price_positive", "dealer_price > 0");
                table.HasCheckConstraint("unit_cost_positive", "unit_cost > 0");
            });
            entity.HasKey(product => new { product.TenantId, product.Id });
            entity.HasIndex(product => new { product.TenantId, product.Sku }).IsUnique();
            entity.HasOne<ProductCategory>().WithMany()
                .HasForeignKey(product => new { product.TenantId, product.CategoryId });
        });

        model.Entity<Warehouse>(entity =>
        {
            entity.ToTable("warehouses", "ops");
            entity.HasKey(warehouse => new { warehouse.TenantId, warehouse.Id });
            entity.HasIndex(warehouse => new { warehouse.TenantId, warehouse.Name }).IsUnique();
            entity.HasOne<City>().WithMany().HasForeignKey(warehouse => warehouse.CityId);
        });

        model.Entity<Dealer>(entity =>
        {
            entity.ToTable("dealers", "ops", table =>
            {
                table.HasCheckConstraint("size_band_is_known", "size_band in ('small', 'medium', 'large')");
                table.HasCheckConstraint("credit_limit_positive", "credit_limit > 0");
                table.HasCheckConstraint("credit_days_not_negative", "credit_days >= 0");
            });
            entity.HasKey(dealer => new { dealer.TenantId, dealer.Id });
            entity.HasIndex(dealer => new { dealer.TenantId, dealer.Code }).IsUnique();
            entity.HasOne<City>().WithMany().HasForeignKey(dealer => dealer.CityId);
        });

        model.Entity<SalesTarget>(entity =>
        {
            entity.ToTable("sales_targets", "ops", table =>
            {
                table.HasCheckConstraint("month_is_first_day", "extract(day from month) = 1");
                table.HasCheckConstraint("region_is_known", CoreTables.KnownRegions);
                table.HasCheckConstraint("amount_not_negative", "amount >= 0");
            });
            entity.HasKey(target => new { target.TenantId, target.Month, target.Region });
        });
    }
}
