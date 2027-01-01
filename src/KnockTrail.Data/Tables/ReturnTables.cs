using Microsoft.EntityFrameworkCore;

namespace KnockTrail.Data.Tables;

/// <summary>Such as Noise or Not starting. Each company has its own list.</summary>
public sealed class ReturnReason : TenantRow
{
    public required long Id { get; init; }
    public required string Name { get; init; }
}

/// <summary>Units of one dispatched line that a dealer sent back.</summary>
public sealed class Return : TenantRow
{
    public required long Id { get; init; }
    public required long DispatchLineId { get; init; }
    public required long BatchId { get; init; }
    public required long DealerId { get; init; }
    public required DateOnly ReturnedOn { get; init; }
    public required int Units { get; init; }

    /// <summary>Empty when nobody wrote down a reason.</summary>
    public long? ReasonId { get; init; }

    /// <summary>Empty while the dealer's claim is open.</summary>
    public DateOnly? SettledOn { get; init; }

    /// <summary>Replaced, credited or rejected. Empty while the dealer's claim is open.</summary>
    public string? Settlement { get; init; }
    public required decimal ReplacementCost { get; init; }
    public required decimal FreightCost { get; init; }
    public required decimal HandlingCost { get; init; }
}

/// <summary>Money given back to a dealer for one return.</summary>
public sealed class CreditNote : TenantRow
{
    public required long Id { get; init; }
    public required long ReturnId { get; init; }
    public required long DealerId { get; init; }
    public required DateOnly IssuedOn { get; init; }
    public required decimal TaxableAmount { get; init; }
    public required decimal GstAmount { get; init; }
    public required decimal RoundOff { get; init; }

    /// <summary>PostgreSQL calculates it from the three amounts above.</summary>
    public decimal TotalAmount { get; private init; }
}

/// <summary>The part of one credit note that reduces one invoice.</summary>
public sealed class CreditNoteAllocation : TenantRow
{
    public required long CreditNoteId { get; init; }
    public required long InvoiceId { get; init; }
    public required long DealerId { get; init; }
    public required decimal Amount { get; init; }
}

internal static class ReturnTables
{
    public static void AddReturnTables(this ModelBuilder model)
    {
        model.Entity<ReturnReason>(entity =>
        {
            entity.ToTable("return_reasons", "ops");
            entity.HasKey(reason => new { reason.TenantId, reason.Id });
            entity.HasIndex(reason => new { reason.TenantId, reason.Name }).IsUnique();
        });

        model.Entity<Return>(entity =>
        {
            entity.ToTable("returns", "ops", table =>
            {
                table.HasCheckConstraint("units_positive", "units > 0");
                table.HasCheckConstraint("settlement_is_known", "settlement in ('replaced', 'credited', 'rejected')");
                table.HasCheckConstraint("settled_says_how", "(settled_on is null) = (settlement is null)");
                table.HasCheckConstraint("settled_after_returned", "settled_on >= returned_on");
                table.HasCheckConstraint("replacement_cost_not_negative", "replacement_cost >= 0");
                table.HasCheckConstraint("freight_cost_not_negative", "freight_cost >= 0");
                table.HasCheckConstraint("handling_cost_not_negative", "handling_cost >= 0");
            });
            entity.HasKey(returned => new { returned.TenantId, returned.Id });
            entity.HasIndex(returned => new { returned.TenantId, returned.DispatchLineId });
            entity.HasIndex(returned => new { returned.TenantId, returned.BatchId });
            entity.HasIndex(returned => new { returned.TenantId, returned.ReturnedOn });
            entity.HasOne<ReturnReason>().WithMany()
                .HasForeignKey(returned => new { returned.TenantId, returned.ReasonId });

            // The batch and the dealer must be those of the line that was sent.
            entity.HasOne<DispatchLine>().WithMany()
                .HasForeignKey(returned => new { returned.TenantId, returned.BatchId, returned.DealerId, returned.DispatchLineId })
                .HasPrincipalKey(sent => new { sent.TenantId, sent.BatchId, sent.DealerId, sent.Id })
                .HasConstraintName("return_matches_dispatch_line");
        });

        model.Entity<CreditNote>(entity =>
        {
            entity.ToTable("credit_notes", "ops", table =>
            {
                table.HasCheckConstraint("taxable_amount_not_negative", "taxable_amount >= 0");
                table.HasCheckConstraint("gst_amount_not_negative", "gst_amount >= 0");
                table.HasCheckConstraint("round_off_under_one_rupee", "round_off > -1 and round_off < 1");
            });
            entity.HasKey(note => new { note.TenantId, note.Id });
            entity.HasIndex(note => new { note.TenantId, note.IssuedOn });
            entity.Property(note => note.TotalAmount).HasComputedColumnSql(MoneyTables.TotalFormula, stored: true);

            // At most one credit note for each return, so nobody is refunded twice.
            entity.HasIndex(note => new { note.TenantId, note.ReturnId }).IsUnique();

            entity.HasOne<Return>().WithMany()
                .HasForeignKey(note => new { note.TenantId, note.DealerId, note.ReturnId })
                .HasPrincipalKey(returned => new { returned.TenantId, returned.DealerId, returned.Id })
                .HasConstraintName("credit_note_matches_return");
        });

        model.Entity<CreditNoteAllocation>(entity =>
        {
            entity.ToTable("credit_note_allocations", "ops", table =>
                table.HasCheckConstraint("amount_positive", "amount > 0"));
            entity.HasKey(allocation => new { allocation.TenantId, allocation.CreditNoteId, allocation.InvoiceId });
            entity.HasIndex(allocation => new { allocation.TenantId, allocation.InvoiceId });

            entity.HasOne<CreditNote>().WithMany()
                .HasForeignKey(allocation => new { allocation.TenantId, allocation.DealerId, allocation.CreditNoteId })
                .HasPrincipalKey(note => new { note.TenantId, note.DealerId, note.Id })
                .HasConstraintName("credit_allocation_matches_credit_note");

            entity.HasOne<Invoice>().WithMany()
                .HasForeignKey(allocation => new { allocation.TenantId, allocation.DealerId, allocation.InvoiceId })
                .HasPrincipalKey(invoice => new { invoice.TenantId, invoice.DealerId, invoice.Id })
                .HasConstraintName("credit_allocation_matches_invoice");
        });
    }
}
