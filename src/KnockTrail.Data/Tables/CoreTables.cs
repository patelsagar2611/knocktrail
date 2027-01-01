using Microsoft.EntityFrameworkCore;

namespace KnockTrail.Data.Tables;

/// <summary>A company whose data is in this database.</summary>
public sealed class Tenant
{
    /// <summary>PostgreSQL sets this number.</summary>
    public long Id { get; init; }
    public required string Name { get; init; }
    public required bool IsDemo { get; init; }

    /// <summary>The day that all screens use as "today".</summary>
    public required DateOnly BusinessDate { get; init; }

    /// <summary>PostgreSQL sets this time.</summary>
    public DateTimeOffset CreatedAt { get; init; }
}

/// <summary>Says which company a public demo scenario shows at the moment.</summary>
public sealed class DemoSlot
{
    public required string Scenario { get; init; }
    public required long CurrentTenantId { get; init; }

    /// <summary>Always true. It lets the database check that the company is a demo company.</summary>
    public bool IsDemo { get; init; } = true;
    public required string Size { get; init; }
    public required int Seed { get; init; }
    public required DateTimeOffset LoadedAt { get; init; }
}

public sealed class City
{
    public required long Id { get; init; }
    public required string Name { get; init; }
    public required string State { get; init; }
    public required string Region { get; init; }
}

internal static class CoreTables
{
    public const string KnownRegions = "region in ('north', 'south', 'east', 'west', 'central')";

    public static void AddCoreTables(this ModelBuilder model)
    {
        model.Entity<Tenant>(entity =>
        {
            entity.ToTable("tenants", "core");
            entity.HasKey(tenant => tenant.Id);
            entity.Property(tenant => tenant.Id).UseIdentityAlwaysColumn();
            entity.Property(tenant => tenant.CreatedAt).HasDefaultValueSql("now()");
        });

        model.Entity<DemoSlot>(entity =>
        {
            entity.ToTable("demo_slots", "core", table =>
            {
                table.HasCheckConstraint("always_demo", "is_demo");
                table.HasCheckConstraint("size_is_known", "size in ('s', 'm', 'l')");
            });
            entity.HasKey(slot => slot.Scenario);
            entity.HasIndex(slot => slot.CurrentTenantId).IsUnique();

            // A public demo must never show a real client.
            entity.HasOne<Tenant>().WithMany()
                .HasForeignKey(slot => new { slot.CurrentTenantId, slot.IsDemo })
                .HasPrincipalKey(tenant => new { tenant.Id, tenant.IsDemo })
                .HasConstraintName("demo_slot_needs_demo_company");
        });

        model.Entity<City>(entity =>
        {
            entity.ToTable("cities", "core", table => table.HasCheckConstraint("region_is_known", KnownRegions));
            entity.HasKey(city => city.Id);
            entity.Property(city => city.Id).ValueGeneratedNever();
            entity.HasIndex(city => new { city.Name, city.State }).IsUnique();
        });
    }
}
