using System.Text.RegularExpressions;
using KnockTrail.Data.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace KnockTrail.Data;

/// <summary>One short conversation with the database. Each web request gets its own.</summary>
public sealed partial class KnockTrailDbContext(DbContextOptions<KnockTrailDbContext> options) : DbContext(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
    {
        // All money is numeric(14,2).
        configuration.Properties<decimal>().HavePrecision(14, 2);

        // EF Core would add an index for every foreign key. We choose our indexes ourselves.
        configuration.Conventions.Remove<ForeignKeyIndexConvention>();
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.AddCoreTables();
        model.AddBasicTables();
        model.AddProductionTables();
        model.AddOrderTables();
        model.AddMoneyTables();
        model.AddReturnTables();

        LinkEveryRowToItsCompany(model);
        NeverDeleteOtherRows(model.Model);
        UseDatabaseNames(model.Model);
    }

    private static void LinkEveryRowToItsCompany(ModelBuilder model)
    {
        foreach (var table in model.Model.GetEntityTypes().Where(table => table.ClrType.IsAssignableTo(typeof(TenantRow))))
        {
            model.Entity(table.ClrType).HasOne(typeof(Tenant)).WithMany().HasForeignKey(nameof(TenantRow.TenantId));
        }
    }

    private static void NeverDeleteOtherRows(IMutableModel model)
    {
        // The default would delete all rows of a company together with the company.
        foreach (var link in model.GetEntityTypes().SelectMany(table => table.GetForeignKeys()))
        {
            link.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }

    /// <summary>Turns C# names into PostgreSQL names, such as DealerId into dealer_id.</summary>
    private static void UseDatabaseNames(IMutableModel model)
    {
        // Columns first, because the names of keys and indexes are made from them.
        foreach (var column in model.GetEntityTypes().SelectMany(table => table.GetProperties()))
        {
            column.SetColumnName(CapitalInsideName().Replace(column.Name, "_$0").ToLowerInvariant());
        }

        foreach (var table in model.GetEntityTypes())
        {
            foreach (var key in table.GetKeys()) key.SetName(key.GetName()?.ToLowerInvariant());
            foreach (var link in table.GetForeignKeys()) link.SetConstraintName(link.GetConstraintName()?.ToLowerInvariant());
            foreach (var index in table.GetIndexes()) index.SetDatabaseName(index.GetDatabaseName()?.ToLowerInvariant());
        }
    }

    [GeneratedRegex("(?<!^)[A-Z]")]
    private static partial Regex CapitalInsideName();
}
