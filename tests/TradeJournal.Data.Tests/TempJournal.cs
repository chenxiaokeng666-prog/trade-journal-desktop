namespace TradeJournal.Data.Tests;

/// <summary>A migrated journal in a temporary folder, deleted after the test.</summary>
internal sealed class TempJournal : IAsyncDisposable
{
    private TempJournal(string folder, JournalDatabase db)
    {
        Folder = folder;
        Database = db;
        Trades = new TradeRepository(db);
    }

    public string Folder { get; }
    public JournalDatabase Database { get; }
    public TradeRepository Trades { get; }

    public static async Task<TempJournal> CreateAsync()
    {
        var folder = Path.Combine(Path.GetTempPath(), "tj-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return new TempJournal(folder, await JournalDatabase.OpenAsync(Path.Combine(folder, "journal.db")));
    }

    public ValueTask DisposeAsync()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(Folder, recursive: true);
        return ValueTask.CompletedTask;
    }
}
