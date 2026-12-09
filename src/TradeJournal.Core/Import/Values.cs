using System.Globalization;

namespace TradeJournal.Core.Import;

/// <summary>Lenient parsing of the number and date shapes exchanges put in their exports.</summary>
public static class Values
{
    private static readonly string[] DateFormats =
    [
        "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-dd HH:mm:ss.fff",
        "yyyy-MM-dd'T'HH:mm:ss",
        "yyyy-MM-dd'T'HH:mm:ss.fff",
        "yyyy-MM-dd'T'HH:mm:ss'Z'",
        "yyyy-MM-dd'T'HH:mm:ss.fff'Z'",
        "yyyy/MM/dd HH:mm:ss",
        "MM/dd/yyyy HH:mm:ss",
        "dd.MM.yyyy HH:mm:ss",
        "yyyy-MM-dd HH:mm",
    ];

    /// <summary>
    /// Parses "1,234.50", "12.5 USDT", "-0.0042", "(3.10)" and "" (→ null). Thousands separators are commas;
    /// a lone comma with no dot is read as a decimal comma.
    /// </summary>
    public static decimal? Decimal(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var s = raw.Trim();
        var negative = false;
        if (s.StartsWith('(') && s.EndsWith(')'))
        {
            negative = true;
            s = s[1..^1];
        }

        var cut = s.IndexOf(' ', StringComparison.Ordinal);
        if (cut > 0)
        {
            s = s[..cut];
        }

        s = s.TrimEnd('%');
        if (s.Contains(',', StringComparison.Ordinal) && !s.Contains('.', StringComparison.Ordinal) && s.Count(c => c == ',') == 1)
        {
            s = s.Replace(',', '.');
        }
        else
        {
            s = s.Replace(",", string.Empty, StringComparison.Ordinal);
        }

        if (!decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            throw new FormatException(FormattableString.Invariant($"Not a number: '{raw}'."));
        }

        return negative ? -value : value;
    }

    public static decimal RequiredDecimal(string? raw, string column) =>
        Decimal(raw) ?? throw new FormatException(FormattableString.Invariant($"Column '{column}' is empty."));

    /// <summary>Parses the common export date shapes and unix seconds or milliseconds. Times without an offset are UTC.</summary>
    public static DateTimeOffset Date(string? raw, string column)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new FormatException(FormattableString.Invariant($"Column '{column}' is empty."));
        }

        var s = raw.Trim();
        if (long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var unix))
        {
            return unix > 100_000_000_000 ? DateTimeOffset.FromUnixTimeMilliseconds(unix) : DateTimeOffset.FromUnixTimeSeconds(unix);
        }

        const DateTimeStyles styles = DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal;
        if (DateTimeOffset.TryParseExact(s, DateFormats, CultureInfo.InvariantCulture, styles, out var exact))
        {
            return exact;
        }

        if (DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, styles, out var loose))
        {
            return loose;
        }

        throw new FormatException(FormattableString.Invariant($"Not a date in column '{column}': '{raw}'."));
    }
}
