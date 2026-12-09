using TradeJournal.Core.Domain;

namespace TradeJournal.Data;

/// <summary>What the trade list and the dashboard show. Every field is optional.</summary>
public sealed record TradeFilter
{
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
    public string? Symbol { get; init; }
    public string? Tag { get; init; }
    public TradeSide? Side { get; init; }

    /// <summary>Matches symbol or notes, case-insensitive.</summary>
    public string? Search { get; init; }

    public static TradeFilter All { get; } = new();
}
