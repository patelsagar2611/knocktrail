using Microsoft.EntityFrameworkCore;

namespace KnockTrail.Data.Tables;

public sealed class Order : TenantRow
{
    public required long Id { get; init; }
    public required string OrderNo { get; init; }
    public required long DealerId { get; init; }
    public required DateOnly OrderedOn { get; init; }
    public required DateOnly PromisedOn { get; init; }

    /// <summary>Empty unless the order was cancelled.</summary>
    public DateOnly? CancelledOn { get; init; }
}

public sealed class OrderLine : TenantRow
{
    public required long Id { get; init; }
    public required long OrderId { get; init; }
    public required long ProductId { get; init; }
    public required int Units { get; init; }
    public required decimal UnitPrice { get; init; }
}

/// <summary>Goods for one order, sent from one warehouse on one day.</summary>
public sealed class Dispatch : TenantRow
{
    public required long Id { get; init; }
    public required long OrderId { get; init; }
    public required long DealerId { get; init; }
    public required long WarehouseId { get; init; }
    public required DateOnly DispatchedOn { get; init; }

    /// <summary>Empty while the goods are on the way.</summary>
    public DateOnly? DeliveredOn { get; init; }
}

/// <summary>Units of one batch that were sent to a dealer. This row makes the batch trace possible.</summary>
public sealed class DispatchLine : TenantRow
{
    public required long Id { get; init; }
    public required long DispatchId { get; init; }
    public required long OrderId { get; init; }
    public required long DealerId { get; init; }
    public required long OrderLineId { get; init; }
    public required long ProductId { get; init; }
    public required long BatchId { get; init; }
    public required int Units { get; init; }
}

internal static class OrderTables
{
    public static void AddOrderTables(this ModelBuilder model)
    {
        model.Entity<Order>(entity =>
        {
            entity.ToTable("orders", "ops", table =>
            {
                table.HasCheckConstraint("promised_after_ordered", "promised_on >= ordered_on");
                table.HasCheckConstraint("cancelled_after_ordered", "cancelled_on >= ordered_on");
            });
            entity.HasKey(order => new { order.TenantId, order.Id });
            entity.HasIndex(order => new { order.TenantId, order.OrderNo }).IsUnique();
            entity.HasIndex(order => new { order.TenantId, order.OrderedOn });
            entity.HasOne<Dealer>().WithMany().HasForeignKey(order => new { order.TenantId, order.DealerId });
        });

        model.Entity<OrderLine>(entity =>
        {
            entity.ToTable("order_lines", "ops", table =>
            {
                table.HasCheckConstraint("units_positive", "units > 0");
                table.HasCheckConstraint("unit_price_not_negative", "unit_price >= 0");
            });
            entity.HasKey(line => new { line.TenantId, line.Id });
            entity.HasOne<Order>().WithMany().HasForeignKey(line => new { line.TenantId, line.OrderId });
            entity.HasOne<Product>().WithMany().HasForeignKey(line => new { line.TenantId, line.ProductId });
        });

        model.Entity<Dispatch>(entity =>
        {
            entity.ToTable("dispatches", "ops", table =>
                table.HasCheckConstraint("delivered_after_dispatched", "delivered_on >= dispatched_on"));
            entity.HasKey(dispatch => new { dispatch.TenantId, dispatch.Id });
            entity.HasIndex(dispatch => new { dispatch.TenantId, dispatch.DispatchedOn });
            entity.HasOne<Warehouse>().WithMany()
                .HasForeignKey(dispatch => new { dispatch.TenantId, dispatch.WarehouseId });

            // A lock: the order must exist AND belong to this dealer.
            // HasPrincipalKey says which columns of "orders" must match, all together.
            entity.HasOne<Order>().WithMany()
                .HasForeignKey(dispatch => new { dispatch.TenantId, dispatch.DealerId, dispatch.OrderId })
                .HasPrincipalKey(order => new { order.TenantId, order.DealerId, order.Id })
                .HasConstraintName("dispatch_goes_to_dealer_who_ordered");
        });

        model.Entity<DispatchLine>(entity =>
        {
            entity.ToTable("dispatch_lines", "ops", table => table.HasCheckConstraint("units_positive", "units > 0"));
            entity.HasKey(line => new { line.TenantId, line.Id });
            entity.HasIndex(line => new { line.TenantId, line.OrderLineId });

            entity.HasOne<Dispatch>().WithMany()
                .HasForeignKey(line => new { line.TenantId, line.OrderId, line.DealerId, line.DispatchId })
                .HasPrincipalKey(dispatch => new { dispatch.TenantId, dispatch.OrderId, dispatch.DealerId, dispatch.Id })
                .HasConstraintName("dispatch_line_matches_dispatch");

            entity.HasOne<OrderLine>().WithMany()
                .HasForeignKey(line => new { line.TenantId, line.OrderId, line.ProductId, line.OrderLineId })
                .HasPrincipalKey(ordered => new { ordered.TenantId, ordered.OrderId, ordered.ProductId, ordered.Id })
                .HasConstraintName("dispatch_line_matches_order_line");

            // A batch of pumps cannot fill an order for fans.
            entity.HasOne<Batch>().WithMany()
                .HasForeignKey(line => new { line.TenantId, line.ProductId, line.BatchId })
                .HasPrincipalKey(batch => new { batch.TenantId, batch.ProductId, batch.Id })
                .HasConstraintName("dispatch_line_matches_batch");
        });
    }
}
