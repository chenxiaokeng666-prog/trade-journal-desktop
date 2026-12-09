using System.Globalization;

namespace TradeJournal.App.ViewModels;

/// <summary>Display formatting. Numbers use the invariant culture so the dashboard reads the same on every machine.</summary>
public static class Fmt
{
    public static CultureInfo Culture { get; } = CultureInfo.InvariantCulture;

    public static string Money(decimal? v, string currency) => v is { } x
        ? (x < 0 ? "−" : string.Empty) + Math.Abs(x).ToString("#,0.00", Culture) + " " + currency
        : "—";

    public static string Percent(decimal? v) => v is { } x ? (x * 100).ToString("0.0", Culture) + " %" : "—";

    public static string R(decimal? v) => v is { } x ? (x >= 0 ? "+" : "−") + Math.Abs(x).ToString("0.00", Culture) + " R" : "—";

    public static string Price(decimal v) => v.ToString(v >= 1000 ? "#,0.00" : v >= 1 ? "0.0000" : "0.000000", Culture);
}
