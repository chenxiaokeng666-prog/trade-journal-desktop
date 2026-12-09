using TradeJournal.Core.Domain;

namespace TradeJournal.Core.Import;

/// <summary>
/// Bybit derivatives "Closed P&amp;L" export: one row per closed position. Bybit's closed P&amp;L is already net of
/// fees; when the opening and closing fee columns are present the gross is rebuilt from them.
/// </summary>
public sealed class BybitClosedPnlImporter : ImporterBase
{
    private static readonly string[] SymbolCol = ["Contracts", "Symbol", "Market"];
    private static readonly string[] DirCol = ["Closing Direction", "Direction", "Side"];
    private static readonly string[] QtyCol = ["Qty", "Quantity", "Closed Qty"];
    private static readonly string[] EntryCol = ["Entry Price", "Avg Entry Price"];
    private static readonly string[] ExitCol = ["Exit Price", "Avg Exit Price"];
    private static readonly string[] PnlCol = ["Closed P&L", "Closed PnL", "Realized P&L"];
    private static readonly string[] CloseTimeCol = ["Trade Time(UTC+0)", "Trade Time", "Close Time", "Updated Time"];
    private static readonly string[] OpenTimeCol = ["Open Time", "Created Time", "Create Time"];
    private static readonly string[] OpenFeeCol = ["Opening Fee", "Open Fee"];
    private static readonly string[] CloseFeeCol = ["Closing Fee", "Close Fee"];
    private static readonly string[] OrderCol = ["Order ID", "OrderId", "Order No."];

    public override string Id => "bybit-closed-pnl-csv";
    public override string DisplayName => "Bybit — Closed P&L";

    protected override IReadOnlyList<string[]> Required => [SymbolCol, DirCol, QtyCol, EntryCol, ExitCol, PnlCol, CloseTimeCol];

    public override ImportOutcome Read(CsvTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        int sym = table.Find(SymbolCol), dir = table.Find(DirCol), qty = table.Find(QtyCol), entry = table.Find(EntryCol), exit = table.Find(ExitCol),
            pnl = table.Find(PnlCol), closeT = table.Find(CloseTimeCol), openT = table.Find(OpenTimeCol), openFee = table.Find(OpenFeeCol),
            closeFee = table.Find(CloseFeeCol), order = table.Find(OrderCol);
        var trades = new List<Trade>();
        var issues = ForEachRow(table, row =>
        {
            var closedAt = Values.Date(Cell(row, closeT), "Trade Time");
            var net = Values.RequiredDecimal(Cell(row, pnl), "Closed P&L");
            var fees = Math.Abs(Values.Decimal(Cell(row, openFee)) ?? 0m) + Math.Abs(Values.Decimal(Cell(row, closeFee)) ?? 0m);
            var direction = Cell(row, dir);

            // "Close Long" / "Sell" close a long; "Close Short" / "Buy" close a short.
            var side = direction.ToUpperInvariant() switch
            {
                "SELL" => TradeSide.Long,
                "BUY" => TradeSide.Short,
                _ => ParseDirection(direction),
            };
            var trade = new Trade
            {
                ExternalId = order >= 0 && Cell(row, order).Length > 0 ? Cell(row, order) : string.Empty,
                Symbol = Cell(row, sym),
                Side = side,
                OpenedAt = openT >= 0 && Cell(row, openT).Length > 0 ? Values.Date(Cell(row, openT), "Open Time") : closedAt,
                ClosedAt = closedAt,
                Quantity = Math.Abs(Values.RequiredDecimal(Cell(row, qty), "Qty")),
                EntryPrice = Values.RequiredDecimal(Cell(row, entry), "Entry Price"),
                ExitPrice = Values.RequiredDecimal(Cell(row, exit), "Exit Price"),
                GrossPnl = net + fees,
                Fees = fees,
            };
            trades.Add(Finish(trade, row, Id));
        });
        return new ImportOutcome(Id, trades, issues, []);
    }
}
