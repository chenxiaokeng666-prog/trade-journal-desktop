using TradeJournal.Core.Domain;

namespace TradeJournal.Core.Import;

/// <summary>OKX "Position history" export: one row per closed position, with open and close times.</summary>
public sealed class OkxPositionHistoryImporter : ImporterBase
{
    private static readonly string[] SymbolCol = ["Instrument", "Instrument ID", "Symbol"];
    private static readonly string[] DirCol = ["Direction", "Position side", "Side"];
    private static readonly string[] OpenTimeCol = ["Open time", "Opened"];
    private static readonly string[] CloseTimeCol = ["Close time", "Closed"];
    private static readonly string[] EntryCol = ["Avg open price", "Open avg price", "Entry price"];
    private static readonly string[] ExitCol = ["Avg close price", "Close avg price", "Exit price"];
    private static readonly string[] QtyCol = ["Closed amount", "Close amount", "Size", "Max position"];
    private static readonly string[] PnlCol = ["PnL", "P&L"];
    private static readonly string[] FeeCol = ["Fee", "Trading fee"];
    private static readonly string[] RealizedCol = ["Realized PnL", "Realized P&L"];

    public override string Id => "okx-positions-csv";
    public override string DisplayName => "OKX — Position history";

    protected override IReadOnlyList<string[]> Required => [SymbolCol, DirCol, OpenTimeCol, CloseTimeCol, EntryCol, ExitCol, QtyCol];

    public override ImportOutcome Read(CsvTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        int sym = table.Find(SymbolCol), dir = table.Find(DirCol), openT = table.Find(OpenTimeCol), closeT = table.Find(CloseTimeCol),
            entry = table.Find(EntryCol), exit = table.Find(ExitCol), qty = table.Find(QtyCol), pnl = table.Find(PnlCol),
            fee = table.Find(FeeCol), realized = table.Find(RealizedCol);
        var trades = new List<Trade>();
        var issues = ForEachRow(table, row =>
        {
            var fees = Math.Abs(Values.Decimal(Cell(row, fee)) ?? 0m);
            var gross = Values.Decimal(Cell(row, pnl));
            if (gross is null)
            {
                var net = Values.Decimal(Cell(row, realized)) ?? throw new FormatException("Neither PnL nor Realized PnL is filled.");
                gross = net + fees;
            }

            var symbol = Cell(row, sym).Replace("-SWAP", string.Empty, StringComparison.OrdinalIgnoreCase).Replace("-", string.Empty, StringComparison.Ordinal);
            var trade = new Trade
            {
                Symbol = symbol,
                Side = ParseDirection(Cell(row, dir)),
                OpenedAt = Values.Date(Cell(row, openT), "Open time"),
                ClosedAt = Values.Date(Cell(row, closeT), "Close time"),
                Quantity = Math.Abs(Values.RequiredDecimal(Cell(row, qty), "Closed amount")),
                EntryPrice = Values.RequiredDecimal(Cell(row, entry), "Avg open price"),
                ExitPrice = Values.RequiredDecimal(Cell(row, exit), "Avg close price"),
                GrossPnl = gross.Value,
                Fees = fees,
            };
            trades.Add(Finish(trade, row, Id));
        });
        return new ImportOutcome(Id, trades, issues, []);
    }
}
