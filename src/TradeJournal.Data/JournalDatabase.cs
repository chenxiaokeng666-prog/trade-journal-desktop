using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace TradeJournal.Data;

/// <summary>Creates contexts for one journal file and keeps its schema migrated.</summary>
public sealed class JournalDatabase
{
    private readonly DbContextOptions<JournalDbContext> _options;

    public JournalDatabase(DbContextOptions<JournalDbContext> options) => _options = options;

    /// <summary>The journal file, created and migrated if needed. WAL mode keeps the UI responsive during imports.</summary>
    public static async Task<JournalDatabase> OpenAsync(string path, CancellationToken ct = default)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var cs = new SqliteConnectionStringBuilder { DataSource = path, Cache = SqliteCacheMode.Shared, ForeignKeys = true }.ToString();
        var db = new JournalDatabase(new DbContextOptionsBuilder<JournalDbContext>().UseSqlite(cs).Options);
        await using var ctx = db.CreateContext();
        await ctx.Database.MigrateAsync(ct).ConfigureAwait(false);
        await ctx.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", ct).ConfigureAwait(false);
        return db;
    }

    public JournalDbContext CreateContext() => new(_options);
}
