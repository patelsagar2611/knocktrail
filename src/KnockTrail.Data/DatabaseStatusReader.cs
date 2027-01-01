using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace KnockTrail.Data;

public sealed class DatabaseStatusReader(KnockTrailDbContext db)
{
    public async Task<DatabaseStatus> ReadAsync(CancellationToken cancel)
    {
        try
        {
            // EF Core matches the column names to the properties of DatabaseStatus.
            return await db.Database
                .SqlQuery<DatabaseStatus>($"""
                    select split_part(current_setting('server_version'), ' ', 1) as "Version",
                           now() as "Time"
                    """)
                .SingleAsync(cancel);
        }
        // EF Core sometimes wraps the Npgsql error in one of its own, so check both levels.
        catch (Exception error) when (error is NpgsqlException || error.InnerException is NpgsqlException)
        {
            throw new DatabaseUnavailableException(error);
        }
    }
}
