namespace KnockTrail.Data;

/// <summary>The database could not be reached, or refused to answer.</summary>
public sealed class DatabaseUnavailableException(Exception cause)
    : Exception("The database is not available.", cause);
