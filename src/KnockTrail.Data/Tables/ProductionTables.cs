using Microsoft.EntityFrameworkCore;

namespace KnockTrail.Data.Tables;

public sealed class ProductionLine : TenantRow
{
    public required long Id { get; init; }
    public required string Name { get; init; }
}

/// <summary>How many units of one product a line should make in one shift.</summary>
public sealed class ProductionPlan : TenantRow
{
    public required DateOnly PlanDate { get; init; }
    public required long LineId { get; init; }
    public required string Shift { get; init; }
    public required long ProductId { get; init; }
    public required int PlannedUnits { get; init; }
}

/// <summary>One product, made on one line and shift over a few days.</summary>
public sealed class Batch : TenantRow
{
    public required long Id { get; init; }
    public required string BatchNo { get; init; }
    public required long ProductId { get; init; }
    public required long LineId { get; init; }
    public required string Shift { get; init; }
    public required DateOnly StartedOn { get; init; }

    /// <summary>Empty while the batch is still being made.</summary>
    public DateOnly? FinishedOn { get; init; }

    /// <summary>The supplier's lot of parts that went into this batch.</summary>
    public required string PartLot { get; init; }
}

/// <summary>What one batch produced on one day.</summary>
public sealed class ProductionRun : TenantRow
{
    public required long BatchId { get; init; }
    public required DateOnly RunDate { get; init; }
    public required int GoodUnits { get; init; }
    public required int RejectedUnits { get; init; }
}

public sealed class Inspection : TenantRow
{
    public required long Id { get; init; }
    public required long BatchId { get; init; }
    public required DateOnly CheckedOn { get; init; }
    public required int SampleUnits { get; init; }
    public required int FailedUnits { get; init; }
}

/// <summary>Stock of one product in one warehouse at the end of one day.</summary>
public sealed class StockDay : TenantRow
{
    public required DateOnly Day { get; init; }
    public required long WarehouseId { get; init; }
    public required long ProductId { get; init; }
    public required int ClosingUnits { get; init; }
}

internal static class ProductionTables
{
    private const string KnownShifts = "shift in ('day', 'night')";

    public static void AddProductionTables(this ModelBuilder model)
    {
        model.Entity<ProductionLine>(entity =>
        {
            entity.ToTable("production_lines", "ops");
            entity.HasKey(line => new { line.TenantId, line.Id });
            entity.HasIndex(line => new { line.TenantId, line.Name }).IsUnique();
        });

        model.Entity<ProductionPlan>(entity =>
        {
            entity.ToTable("production_plans", "ops", table =>
            {
                table.HasCheckConstraint("shift_is_known", KnownShifts);
                table.HasCheckConstraint("planned_units_positive", "planned_units > 0");
            });
            entity.HasKey(plan => new { plan.TenantId, plan.PlanDate, plan.LineId, plan.Shift, plan.ProductId });
            entity.HasOne<ProductionLine>().WithMany().HasForeignKey(plan => new { plan.TenantId, plan.LineId });
            entity.HasOne<Product>().WithMany().HasForeignKey(plan => new { plan.TenantId, plan.ProductId });
        });

        model.Entity<Batch>(entity =>
        {
            entity.ToTable("batches", "ops", table =>
            {
                table.HasCheckConstraint("shift_is_known", KnownShifts);
                table.HasCheckConstraint("finished_after_started", "finished_on >= started_on");
            });
            entity.HasKey(batch => new { batch.TenantId, batch.Id });
            entity.HasIndex(batch => new { batch.TenantId, batch.BatchNo }).IsUnique();
            entity.HasIndex(batch => new { batch.TenantId, batch.FinishedOn });
            entity.HasOne<Product>().WithMany().HasForeignKey(batch => new { batch.TenantId, batch.ProductId });
            entity.HasOne<ProductionLine>().WithMany().HasForeignKey(batch => new { batch.TenantId, batch.LineId });
        });

        model.Entity<ProductionRun>(entity =>
        {
            entity.ToTable("production_runs", "ops", table =>
            {
                table.HasCheckConstraint("good_units_not_negative", "good_units >= 0");
                table.HasCheckConstraint("rejected_units_not_negative", "rejected_units >= 0");
            });
            entity.HasKey(run => new { run.TenantId, run.BatchId, run.RunDate });
            entity.HasIndex(run => new { run.TenantId, run.RunDate });
            entity.HasOne<Batch>().WithMany().HasForeignKey(run => new { run.TenantId, run.BatchId });
        });

        model.Entity<Inspection>(entity =>
        {
            entity.ToTable("inspections", "ops", table =>
            {
                table.HasCheckConstraint("sample_units_positive", "sample_units > 0");
                table.HasCheckConstraint("failed_units_within_sample", "failed_units between 0 and sample_units");
            });
            entity.HasKey(inspection => new { inspection.TenantId, inspection.Id });
            entity.HasIndex(inspection => new { inspection.TenantId, inspection.BatchId });
            entity.HasOne<Batch>().WithMany()
                .HasForeignKey(inspection => new { inspection.TenantId, inspection.BatchId });
        });

        model.Entity<StockDay>(entity =>
        {
            entity.ToTable("stock_daily", "ops", table =>
                table.HasCheckConstraint("closing_units_not_negative", "closing_units >= 0"));
            entity.HasKey(stock => new { stock.TenantId, stock.Day, stock.WarehouseId, stock.ProductId });
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(stock => new { stock.TenantId, stock.WarehouseId });
            entity.HasOne<Product>().WithMany().HasForeignKey(stock => new { stock.TenantId, stock.ProductId });
        });
    }
}
