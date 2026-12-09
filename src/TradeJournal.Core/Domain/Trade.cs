namespace TradeJournal.Core.Domain;

/// <summary>Direction of a round-trip trade.</summary>
public enum TradeSide
{
    Long,
    Short,
}

/// <summary>
/// One closed round trip: the position went from flat to open and back to flat.
/// Money values are in the quote currency of the instrument (USDT for most perpetuals).
/// </summary>
public sealed class Trade
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Where the trade came from, e.g. <c>binance-csv</c>, <c>bybit-api</c>, <c>manual</c>.</summary>
    public string Source { get; set; } = "manual";

    /// <summary>Stable id inside <see cref="Source"/>. Re-importing the same file never creates duplicates.</summary>
    public string ExternalId { get; set; } = string.Empty;

    public string Symbol { get; set; } = string.Empty;
    public TradeSide Side { get; set; }
    public DateTimeOffset OpenedAt { get; set; }
    public DateTimeOffset ClosedAt { get; set; }
    public decimal Quantity { get; set; }
    public decimal EntryPrice { get; set; }
    public decimal ExitPrice { get; set; }

    /// <summary>Realised profit before fees.</summary>
    public decimal GrossPnl { get; set; }

    /// <summary>Fees paid, as a positive number.</summary>
    public decimal Fees { get; set; }

    /// <summary>Money at risk when the trade was opened (entry to stop × size). Needed for R multiples.</summary>
    public decimal? InitialRisk { get; set; }

    /// <summary>Maximum favourable excursion in money: the best open profit the trade reached.</summary>
    public decimal? Mfe { get; set; }

    /// <summary>Maximum adverse excursion in money, as a positive number: the worst open loss.</summary>
    public decimal? Mae { get; set; }

    public string? Notes { get; set; }
    public List<Tag> Tags { get; set; } = [];
    public List<Attachment> Attachments { get; set; } = [];

    public decimal NetPnl => GrossPnl - Fees;

    /// <summary>Result in R (net P&amp;L divided by the initial risk), or null when the risk is unknown.</summary>
    public decimal? RMultiple => InitialRisk is > 0 ? decimal.Round(NetPnl / InitialRisk.Value, 4) : null;

    public TimeSpan Duration => ClosedAt - OpenedAt;

    /// <summary>Share of the best open profit that was kept (net P&amp;L / MFE). Null without MFE.</summary>
    public decimal? Capture => Mfe is > 0 ? decimal.Round(NetPnl / Mfe.Value, 4) : null;

    public TradeOutcome Outcome => NetPnl switch
    {
        > 0 => TradeOutcome.Win,
        < 0 => TradeOutcome.Loss,
        _ => TradeOutcome.Breakeven,
    };
}

public enum TradeOutcome
{
    Win,
    Loss,
    Breakeven,
}
