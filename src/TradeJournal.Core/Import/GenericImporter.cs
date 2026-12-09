using TradeJournal.Core.Domain;

namespace TradeJournal.Core.Import;

/// <summary>
/// The journal's own format, for any broker: one row per closed trade. Optional columns carry risk, MFE/MAE,
/// tags (separated by <c>;</c> or <c>|</c>) and notes. See docs/import-formats.md.
/// </summary>
public sealed class GenericImporter : ImporterBase
{
    private static readonly string[] SymbolCol = ["symbol", "ticker", "instrument"];
    private static readonly string[] SideCol = ["side", "direction"];
    private static readonly string[] OpenCol = ["opened_at", "open_time", "entry_time"];
    private static readonly string[] CloseCol = ["closed_at", "close_time", "exit_time"];
    private static readonly string[] QtyCol = ["qty", "quantity", "size"];
    private static readonly string[] EntryCol = ["entry", "entry_price"];
    private static readonly string[] ExitCol = ["exit", "exit_price"];
    private static readonly string[] PnlCol = ["pnl", "gross_pnl", "profit"];
    private static readonly string[] FeesCol = ["fees", "fee", "commission"];
    private static readonly string[] RiskCol = ["risk", "initial_risk"];
    private static readonly string[] MfeCol = ["mfe"];
    private static readonly string[] MaeCol = ["mae"];
    private static readonly string[] TagsCol = ["tags"];
    private static readonly string[] NotesCol = ["notes", "note", "comment"];
    private static readonly string[] IdCol = ["id", "trade_id"];

    public override string Id => "generic-csv";
    public override string DisplayName => "Generic CSV (any broker)";

    protected override IReadOnlyList<string[]> Required => [SymbolCol, SideCol, OpenCol, CloseCol, QtyCol, EntryCol, ExitCol];

    public override ImportOutcome Read(CsvTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        int sym = table.Find(SymbolCol), side = table.Find(SideCol), open = table.Find(OpenCol), close = table.Find(CloseCol), qty = table.Find(QtyCol),
            entry = table.Find(EntryCol), exit = table.Find(ExitCol), pnl = table.Find(PnlCol), fees = table.Find(FeesCol), risk = table.Find(RiskCol),
            mfe = table.Find(MfeCol), mae = table.Find(MaeCol), tags = table.Find(TagsCol), notes = table.Find(NotesCol), id = table.Find(IdCol);
        var trades = new List<Trade>();
        var issues = ForEachRow(table, row =>
        {
            var trade = new Trade
            {
                ExternalId = Cell(row, id),
                Symbol = Cell(row, sym),
                Side = ParseDirection(Cell(row, side)),
                OpenedAt = Values.Date(Cell(row, open), "opened_at"),
                ClosedAt = Values.Date(Cell(row, close), "closed_at"),
                Quantity = Math.Abs(Values.RequiredDecimal(Cell(row, qty), "qty")),
                EntryPrice = Values.RequiredDecimal(Cell(row, entry), "entry"),
                ExitPrice = Values.RequiredDecimal(Cell(row, exit), "exit"),
                Fees = Math.Abs(Values.Decimal(Cell(row, fees)) ?? 0m),
                InitialRisk = Values.Decimal(Cell(row, risk)),
                Mfe = Values.Decimal(Cell(row, mfe)),
                Mae = Values.Decimal(Cell(row, mae)) is { } m ? Math.Abs(m) : null,
                Notes = Cell(row, notes) is { Length: > 0 } n ? n : null,
            };
            if (trade.ClosedAt < trade.OpenedAt)
            {
                throw new FormatException("closed_at is before opened_at.");
            }

            var direction = trade.Side == TradeSide.Long ? 1m : -1m;
            trade.GrossPnl = Values.Decimal(Cell(row, pnl)) ?? ((trade.ExitPrice - trade.EntryPrice) * trade.Quantity * direction);
            foreach (var name in Cell(row, tags).Split([';', '|'], StringSplitOptions.RemoveEmptyEntries))
            {
                var normalized = Tag.Normalize(name);
                if (normalized.Length > 0 && trade.Tags.All(t => t.Name != normalized))
                {
                    trade.Tags.Add(new Tag { Name = normalized });
                }
            }

            trades.Add(Finish(trade, row, Id));
        });
        return new ImportOutcome(Id, trades, issues, []);
    }
}
