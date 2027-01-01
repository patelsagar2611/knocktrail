namespace KnockTrail.Data.Tables;

/// <summary>A row that belongs to one company. Every table in the schema "ops" uses this.</summary>
public abstract class TenantRow
{
    public required long TenantId { get; init; }
}
