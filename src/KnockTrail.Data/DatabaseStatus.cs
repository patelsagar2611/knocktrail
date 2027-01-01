namespace KnockTrail.Data;

/// <summary>What the database says about itself.</summary>
public sealed record DatabaseStatus(string Version, DateTimeOffset Time);
