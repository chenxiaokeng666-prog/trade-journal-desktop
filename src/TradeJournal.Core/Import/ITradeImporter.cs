using TradeJournal.Core.Domain;

namespace TradeJournal.Core.Import;

/// <summary>A row the importer could not use, with the reason. Rows are 1-based and count the header as row 1.</summary>
public sealed record ImportIssue(int Row, string Message);

/// <summary>What one CSV file produced.</summary>
/// <param name="Format">Importer id that read the file.</param>
/// <param name="Trades">Closed round trips.</param>
/// <param name="Issues">Rows that were skipped.</param>
/// <param name="StillOpen">Symbols whose position was still open at the end of a fill-level export.</param>
public sealed record ImportOutcome(string Format, IReadOnlyList<Trade> Trades, IReadOnlyList<ImportIssue> Issues, IReadOnlyList<string> StillOpen);

/// <summary>Reads one exchange's export format.</summary>
public interface ITradeImporter
{
    /// <summary>Short stable id, also used as <see cref="Trade.Source"/>.</summary>
    string Id { get; }

    string DisplayName { get; }

    /// <summary>True when every column this format needs is present.</summary>
    bool CanRead(CsvTable table);

    ImportOutcome Read(CsvTable table);
}
