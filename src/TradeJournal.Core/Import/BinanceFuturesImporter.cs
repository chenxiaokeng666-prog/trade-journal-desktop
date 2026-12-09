using TradeJournal.Core.Domain;

namespace TradeJournal.Core.Import;

/// <summary>
/// Binance USDⓈ-M "Trade History" export: one row per fill. Fills are rebuilt into round trips with
/// <see cref="PositionBuilder"/>. Fees paid in BNB cannot be valued from the file and are counted as zero (reported as an issue once).
/// </summary>
public sealed class BinanceFuturesImporter : ImporterBase
{
    private static readonly string[] TimeCol = ["Date(UTC)", "Time", "Date", "Time(UTC)"];
    private static readonly string[] SymbolCol = ["Symbol", "Pair"];
    private static readonly string[] SideCol = ["Side"];
    private static readonly string[] PriceCol = ["Price"];
    private static readonly string[] QtyCol = ["Quantity", "Qty", "Executed"];
    private static readonly string[] FeeCol = ["Fee", "Commission"];
    private static readonly string[] FeeAssetCol = ["Fee Asset", "Fee Coin", "Commission Asset"];
    private static readonly string[] RealizedCol = ["Realized Profit", "Realized PnL"];
    private static readonly string[] IdCol = ["Trade ID", "TradeId", "Id"];

    public override string Id => "binance-futures-csv";
    public override string DisplayName => "Binance Futures — Trade History";

    protected override IReadOnlyList<string[]> Required => [TimeCol, SymbolCol, SideCol, PriceCol, QtyCol, RealizedCol];

    public override ImportOutcome Read(CsvTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        int time = table.Find(TimeCol), sym = table.Find(SymbolCol), side = table.Find(SideCol), price = table.Find(PriceCol),
            qty = table.Find(QtyCol), fee = table.Find(FeeCol), feeAsset = table.Find(FeeAssetCol), id = table.Find(IdCol);
        var fills = new List<Fill>();
        var bnbFees = false;
        var issues = ForEachRow(table, row =>
        {
            var asset = Cell(row, feeAsset);
            var feeText = Cell(row, fee);
            var feeValue = Values.Decimal(feeText) ?? 0m;
            if (asset.Equals("BNB", StringComparison.OrdinalIgnoreCase) || feeText.EndsWith("BNB", StringComparison.OrdinalIgnoreCase))
            {
                bnbFees = true;
                feeValue = 0m;
            }

            var sideText = Cell(row, side).ToUpperInvariant();
            var fillSide = sideText switch
            {
                "BUY" => FillSide.Buy,
                "SELL" => FillSide.Sell,
                _ => throw new FormatException(FormattableString.Invariant($"Unknown side '{sideText}'.")),
            };
            fills.Add(new Fill(
                Values.Date(Cell(row, time), "Date(UTC)"),
                Cell(row, sym),
                fillSide,
                Math.Abs(Values.RequiredDecimal(Cell(row, qty), "Quantity")),
                Values.RequiredDecimal(Cell(row, price), "Price"),
                Math.Abs(feeValue),
                id >= 0 ? Cell(row, id) : null));
        });

        if (bnbFees)
        {
            issues.Add(new ImportIssue(0, "Some fees were paid in BNB; they are not included in net P&L."));
        }

        var builder = new PositionBuilder(Id);
        var trades = new List<Trade>();
        foreach (var f in fills.OrderBy(f => f.Time))
        {
            trades.AddRange(builder.Add(f));
        }

        return new ImportOutcome(Id, trades, issues, builder.OpenSymbols.ToList());
    }
}
