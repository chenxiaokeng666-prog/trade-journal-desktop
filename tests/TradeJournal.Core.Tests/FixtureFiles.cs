using TradeJournal.Core.Import;

namespace TradeJournal.Core.Tests;

internal static class FixtureFiles
{
    public static CsvTable Load(string name) => CsvTable.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name)));
}
