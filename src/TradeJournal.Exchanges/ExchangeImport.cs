using TradeJournal.Core.Domain;

namespace TradeJournal.Exchanges;

/// <summary>Raised when an exchange refuses a request. The message is safe to show: it never contains the key.</summary>
public sealed class ExchangeException(string message) : Exception(message);

/// <summary>Progress of a history download: which window is being fetched and how many trades so far.</summary>
public sealed record ImportProgress(DateTimeOffset WindowStart, DateTimeOffset WindowEnd, int TradesSoFar);

/// <summary>A read-only history source.</summary>
public interface IExchangeHistory
{
    string Exchange { get; }

    /// <summary>Downloads closed trades between <paramref name="since"/> and <paramref name="until"/>.</summary>
    Task<IReadOnlyList<Trade>> ClosedTradesAsync(DateTimeOffset since, DateTimeOffset until, IReadOnlyList<string> symbols, IProgress<ImportProgress>? progress = null, CancellationToken ct = default);
}

public static class TimeWindows
{
    /// <summary>Splits [from, to) into consecutive windows no longer than <paramref name="max"/> (both exchanges cap a request at 7 days).</summary>
    public static IEnumerable<(DateTimeOffset Start, DateTimeOffset End)> Split(DateTimeOffset from, DateTimeOffset to, TimeSpan max)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(max, TimeSpan.Zero);
        for (var start = from; start < to; start += max)
        {
            var end = start + max < to ? start + max : to;
            yield return (start, end);
        }
    }
}
