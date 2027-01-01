using Microsoft.EntityFrameworkCore;

namespace KnockTrail.Data;

/// <summary>One short conversation with the database. Each web request gets its own.</summary>
public sealed class KnockTrailDbContext(DbContextOptions<KnockTrailDbContext> options) : DbContext(options);
