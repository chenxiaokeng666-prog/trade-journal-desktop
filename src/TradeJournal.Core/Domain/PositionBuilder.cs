using System.Security.Cryptography;
using System.Text;

namespace TradeJournal.Core.Domain;

/// <summary>
/// Turns a stream of fills into closed round trips. A round trip starts when a symbol's position leaves zero and
/// ends when it returns to zero. A fill that crosses zero closes the current trade and opens the next one with the
/// remainder; its fee is split pro rata. Prices use the average-cost method, so partial exits and scale-ins give the
/// same realised P&amp;L the exchanges report.
/// </summary>
public sealed class PositionBuilder
{
    private readonly Dictionary<string, OpenPosition> _open = new(StringComparer.OrdinalIgnoreCase);
    private readonly string _source;

    public PositionBuilder(string source) => _source = source;

    /// <summary>Positions that are still open after the last fill, by symbol.</summary>
    public IReadOnlyCollection<string> OpenSymbols => _open.Keys;

    /// <summary>Builds every closed trade from <paramref name="fills"/> (any order; they are sorted by time).</summary>
    public static IReadOnlyList<Trade> Build(string source, IEnumerable<Fill> fills)
    {
        var builder = new PositionBuilder(source);
        var trades = new List<Trade>();
        foreach (var fill in fills.OrderBy(f => f.Time).ThenBy(f => f.Id, StringComparer.Ordinal))
        {
            trades.AddRange(builder.Add(fill));
        }

        return trades;
    }

    /// <summary>Applies one fill and returns the trades it closed (zero, or one; two is impossible).</summary>
    public IReadOnlyList<Trade> Add(Fill fill)
    {
        ArgumentNullException.ThrowIfNull(fill);
        if (fill.Quantity <= 0)
        {
            throw new ArgumentException("Fill quantity must be positive.", nameof(fill));
        }

        var signed = fill.Side == FillSide.Buy ? fill.Quantity : -fill.Quantity;
        if (!_open.TryGetValue(fill.Symbol, out var pos))
        {
            _open[fill.Symbol] = OpenPosition.Start(fill, signed, fill.Fee);
            return [];
        }

        var sameDirection = Math.Sign(signed) == Math.Sign(pos.Net);
        if (sameDirection)
        {
            pos.AddToPosition(fill, signed, fill.Fee);
            return [];
        }

        var closing = Math.Min(Math.Abs(signed), Math.Abs(pos.Net));
        var share = closing / fill.Quantity;
        pos.Reduce(fill, closing, fill.Fee * share);
        if (pos.Net != 0)
        {
            return [];
        }

        _open.Remove(fill.Symbol);
        var trade = pos.ToTrade(_source);
        var remainder = Math.Abs(signed) - closing;
        if (remainder > 0)
        {
            var rest = fill with { Quantity = remainder };
            _open[fill.Symbol] = OpenPosition.Start(rest, Math.Sign(signed) * remainder, fill.Fee - (fill.Fee * share));
        }

        return [trade];
    }

    private sealed class OpenPosition
    {
        private readonly List<string> _ids = [];

        public required string Symbol { get; init; }
        public required TradeSide Side { get; init; }
        public required DateTimeOffset OpenedAt { get; init; }
        public DateTimeOffset LastAt { get; private set; }
        public decimal Net { get; private set; }
        public decimal AvgEntry { get; private set; }
        public decimal OpenedQty { get; private set; }
        public decimal ClosedQty { get; private set; }
        public decimal ExitNotional { get; private set; }
        public decimal Gross { get; private set; }
        public decimal Fees { get; private set; }

        public static OpenPosition Start(Fill fill, decimal signed, decimal fee)
        {
            var p = new OpenPosition
            {
                Symbol = fill.Symbol.ToUpperInvariant(),
                Side = signed > 0 ? TradeSide.Long : TradeSide.Short,
                OpenedAt = fill.Time,
            };
            p.AddToPosition(fill, signed, fee);
            return p;
        }

        public void AddToPosition(Fill fill, decimal signed, decimal fee)
        {
            var newNet = Net + signed;
            AvgEntry = ((AvgEntry * Math.Abs(Net)) + (fill.Price * Math.Abs(signed))) / Math.Abs(newNet);
            Net = newNet;
            OpenedQty += Math.Abs(signed);
            Fees += fee;
            Touch(fill);
        }

        public void Reduce(Fill fill, decimal qty, decimal fee)
        {
            var direction = Side == TradeSide.Long ? 1m : -1m;
            Gross += (fill.Price - AvgEntry) * qty * direction;
            ExitNotional += fill.Price * qty;
            ClosedQty += qty;
            Net -= direction * qty;
            Fees += fee;
            Touch(fill);
        }

        public Trade ToTrade(string source) => new()
        {
            Source = source,
            ExternalId = StableId(source, Symbol, OpenedAt, _ids),
            Symbol = Symbol,
            Side = Side,
            OpenedAt = OpenedAt,
            ClosedAt = LastAt,
            Quantity = OpenedQty,
            EntryPrice = decimal.Round(AvgEntry, 8),
            ExitPrice = ClosedQty == 0 ? 0 : decimal.Round(ExitNotional / ClosedQty, 8),
            GrossPnl = decimal.Round(Gross, 8),
            Fees = decimal.Round(Fees, 8),
        };

        private void Touch(Fill fill)
        {
            LastAt = fill.Time;
            _ids.Add(fill.Id ?? FormattableString.Invariant($"{fill.Time.ToUnixTimeMilliseconds()}:{fill.Side}:{fill.Quantity}:{fill.Price}"));
        }
    }

    internal static string StableId(string source, string symbol, DateTimeOffset openedAt, IEnumerable<string> parts)
    {
        var text = string.Join('|', new[] { source, symbol, openedAt.ToUnixTimeMilliseconds().ToString(System.Globalization.CultureInfo.InvariantCulture) }.Concat(parts));
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..24];
    }
}
