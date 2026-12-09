using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TradeJournal.App.Services;
using TradeJournal.Core.Domain;
using TradeJournal.Core.Stats;
using TradeJournal.Data;

namespace TradeJournal.App.ViewModels;

public enum Period
{
    All,
    Days90,
    Days30,
    Days7,
}

/// <summary>A KPI tile: label, value, a short note and the icon key.</summary>
public sealed record Tile(string Label, string Value, string Note, string Icon, int Tone);

public sealed partial class DashboardViewModel(TradeRepository repository, SettingsStore settings, TimeProvider clock) : ObservableObject
{
    [ObservableProperty]
    private Period _period = Period.All;

    [ObservableProperty]
    private BreakdownBy _breakdown = BreakdownBy.Symbol;

    [ObservableProperty]
    private string? _symbol;

    [ObservableProperty]
    private string? _tag;

    [ObservableProperty]
    private IReadOnlyList<EquityPoint> _equity = [];

    [ObservableProperty]
    private IReadOnlyList<BreakdownRow> _rows = [];

    [ObservableProperty]
    private IReadOnlyList<(decimal From, int Count)> _distribution = [];

    [ObservableProperty]
    private bool _isEmpty = true;

    [ObservableProperty]
    private string _subtitle = string.Empty;

    private IReadOnlyList<Trade> _trades = [];

    public ObservableCollection<Tile> Tiles { get; } = [];
    public ObservableCollection<string> Symbols { get; } = [];
    public ObservableCollection<string> TagNames { get; } = [];

    partial void OnPeriodChanged(Period value) => _ = LoadAsync();
    partial void OnSymbolChanged(string? value) => _ = LoadAsync();
    partial void OnTagChanged(string? value) => _ = LoadAsync();
    partial void OnBreakdownChanged(BreakdownBy value) => Rows = JournalStats.Breakdown(_trades, value, settings.Zone());

    [RelayCommand]
    private void ClearFilters()
    {
        Symbol = null;
        Tag = null;
        Period = Period.All;
    }

    public async Task LoadAsync()
    {
        var now = clock.GetUtcNow();
        var from = Period switch
        {
            Period.Days90 => now.AddDays(-90),
            Period.Days30 => now.AddDays(-30),
            Period.Days7 => now.AddDays(-7),
            _ => (DateTimeOffset?)null,
        };
        _trades = await repository.QueryAsync(new TradeFilter { From = from, Symbol = Symbol, Tag = Tag });
        Reset(Symbols, await repository.SymbolsAsync());
        Reset(TagNames, await repository.TagNamesAsync());

        var s = JournalStats.Summarize(_trades);
        IsEmpty = s.Trades == 0;
        Equity = JournalStats.EquityCurve(_trades);
        Rows = JournalStats.Breakdown(_trades, Breakdown, settings.Zone());
        Distribution = JournalStats.RDistribution(_trades);
        Subtitle = s.Trades == 0 ? "No trades in this view yet." : $"{s.Trades} trades · {_trades.Min(t => t.OpenedAt):d MMM yyyy} – {_trades.Max(t => t.ClosedAt):d MMM yyyy}";

        var cur = settings.Current.Currency;
        Tiles.Clear();
        Tiles.Add(new Tile("Net P&L", Fmt.Money(s.NetPnl, cur), $"fees {Fmt.Money(s.Fees, cur)}", "IconPnl", Math.Sign(s.NetPnl)));
        Tiles.Add(new Tile("Win rate", Fmt.Percent(s.WinRate), $"{s.Wins} W · {s.Losses} L · {s.Breakeven} BE", "IconTarget", 0));
        Tiles.Add(new Tile("Expectancy", Fmt.R(s.ExpectancyR), s.TradesWithRisk == 0 ? "add risk to see R" : $"{Fmt.Money(s.Expectancy, cur)} per trade · {s.TradesWithRisk} with risk", "IconScale", Math.Sign(s.ExpectancyR ?? 0)));
        Tiles.Add(new Tile("Profit factor", s.ProfitFactor is { } pf ? pf.ToString("0.00", Fmt.Culture) : "—", $"avg win {Fmt.Money(s.AverageWin, cur)} · loss {Fmt.Money(s.AverageLoss, cur)}", "IconCount", 0));
        Tiles.Add(new Tile("Max drawdown", Fmt.Money(-s.MaxDrawdown, cur), $"streaks {s.LongestWinStreak} W / {s.LongestLossStreak} L", "IconDrawdown", s.MaxDrawdown > 0 ? -1 : 0));
        Tiles.Add(new Tile("MFE / MAE", s.TradesWithExcursion == 0 ? "—" : $"{Fmt.Money(s.AverageMfe, cur)} / {Fmt.Money(s.AverageMae, cur)}", s.AverageCapture is { } c ? $"winners kept {c:P0} of their best open profit" : "add MFE/MAE per trade", "IconExcursion", 0));
    }

    private static void Reset(ObservableCollection<string> target, IEnumerable<string> items)
    {
        var list = items.ToList();
        if (target.SequenceEqual(list))
        {
            return;
        }

        target.Clear();
        foreach (var i in list)
        {
            target.Add(i);
        }
    }
}
