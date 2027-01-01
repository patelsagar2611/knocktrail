using Microsoft.EntityFrameworkCore;

namespace KnockTrail.Data.Tables;

/// <summary>A bill for goods of one dispatch. One dispatch can have several invoices.</summary>
public sealed class Invoice : TenantRow
{
    public required long Id { get; init; }
    public required string InvoiceNo { get; init; }
    public required long DispatchId { get; init; }
    public required long DealerId { get; init; }
    public required DateOnly InvoicedOn { get; init; }
    public required DateOnly DueOn { get; init; }

    /// <summary>The price before GST. Sales figures use this.</summary>
    public required decimal TaxableAmount { get; init; }
    public required decimal GstAmount { get; init; }

    /// <summary>The small adjustment that makes the total a whole rupee.</summary>
    public required decimal RoundOff { get; init; }

    /// <summary>What the dealer owes. PostgreSQL calculates it from the three amounts above.</summary>
    public decimal TotalAmount { get; private init; }
}

/// <summary>Says on which invoice one dispatched line is billed. A line is billed only once.</summary>
public sealed class InvoiceLine : TenantRow
{
    public required long DispatchLineId { get; init; }
    public required long DispatchId { get; init; }
    public required long InvoiceId { get; init; }
    public required decimal TaxableAmount { get; init; }
}

public sealed class Payment : TenantRow
{
    public required long Id { get; init; }
    public required long DealerId { get; init; }
    public required DateOnly PaidOn { get; init; }
    public required decimal Amount { get; init; }
}

/// <summary>The part of one payment that settles one invoice.</summary>
public sealed class PaymentAllocation : TenantRow
{
    public required long PaymentId { get; init; }
    public required long InvoiceId { get; init; }
    public required long DealerId { get; init; }
    public required decimal Amount { get; init; }
}

internal static class MoneyTables
{
    /// <summary>Invoices and credit notes calculate their total in the same way.</summary>
    public const string TotalFormula = "taxable_amount + gst_amount + round_off";

    public static void AddMoneyTables(this ModelBuilder model)
    {
        model.Entity<Invoice>(entity =>
        {
            entity.ToTable("invoices", "ops", table =>
            {
                table.HasCheckConstraint("due_after_invoiced", "due_on >= invoiced_on");
                table.HasCheckConstraint("taxable_amount_not_negative", "taxable_amount >= 0");
                table.HasCheckConstraint("gst_amount_not_negative", "gst_amount >= 0");
                table.HasCheckConstraint("round_off_under_one_rupee", "round_off > -1 and round_off < 1");
            });
            entity.HasKey(invoice => new { invoice.TenantId, invoice.Id });
            entity.HasIndex(invoice => new { invoice.TenantId, invoice.InvoiceNo }).IsUnique();
            entity.HasIndex(invoice => new { invoice.TenantId, invoice.InvoicedOn });
            entity.Property(invoice => invoice.TotalAmount).HasComputedColumnSql(TotalFormula, stored: true);

            entity.HasOne<Dispatch>().WithMany()
                .HasForeignKey(invoice => new { invoice.TenantId, invoice.DealerId, invoice.DispatchId })
                .HasPrincipalKey(dispatch => new { dispatch.TenantId, dispatch.DealerId, dispatch.Id })
                .HasConstraintName("invoice_goes_to_dealer_who_got_goods");
        });

        model.Entity<InvoiceLine>(entity =>
        {
            entity.ToTable("invoice_lines", "ops", table =>
                table.HasCheckConstraint("taxable_amount_not_negative", "taxable_amount >= 0"));

            // The dispatched line is the whole key, so the same goods cannot be billed twice.
            entity.HasKey(line => new { line.TenantId, line.DispatchLineId });
            entity.HasIndex(line => new { line.TenantId, line.InvoiceId });

            entity.HasOne<DispatchLine>().WithMany()
                .HasForeignKey(line => new { line.TenantId, line.DispatchId, line.DispatchLineId })
                .HasPrincipalKey(dispatched => new { dispatched.TenantId, dispatched.DispatchId, dispatched.Id })
                .HasConstraintName("invoice_line_matches_dispatch_line");

            entity.HasOne<Invoice>().WithMany()
                .HasForeignKey(line => new { line.TenantId, line.DispatchId, line.InvoiceId })
                .HasPrincipalKey(invoice => new { invoice.TenantId, invoice.DispatchId, invoice.Id })
                .HasConstraintName("invoice_line_matches_invoice");
        });

        model.Entity<Payment>(entity =>
        {
            entity.ToTable("payments", "ops", table => table.HasCheckConstraint("amount_positive", "amount > 0"));
            entity.HasKey(payment => new { payment.TenantId, payment.Id });
            entity.HasIndex(payment => new { payment.TenantId, payment.PaidOn });
            entity.HasOne<Dealer>().WithMany().HasForeignKey(payment => new { payment.TenantId, payment.DealerId });
        });

        model.Entity<PaymentAllocation>(entity =>
        {
            entity.ToTable("payment_allocations", "ops", table =>
                table.HasCheckConstraint("amount_positive", "amount > 0"));
            entity.HasKey(allocation => new { allocation.TenantId, allocation.PaymentId, allocation.InvoiceId });
            entity.HasIndex(allocation => new { allocation.TenantId, allocation.InvoiceId });

            // Both locks use the same dealer, so a payment cannot settle the invoice of another dealer.
            entity.HasOne<Payment>().WithMany()
                .HasForeignKey(allocation => new { allocation.TenantId, allocation.DealerId, allocation.PaymentId })
                .HasPrincipalKey(payment => new { payment.TenantId, payment.DealerId, payment.Id })
                .HasConstraintName("allocation_matches_payment");

            entity.HasOne<Invoice>().WithMany()
                .HasForeignKey(allocation => new { allocation.TenantId, allocation.DealerId, allocation.InvoiceId })
                .HasPrincipalKey(invoice => new { invoice.TenantId, invoice.DealerId, invoice.Id })
                .HasConstraintName("allocation_matches_invoice");
        });
    }
}
