using System.Globalization;
using System.Net;
using System.Text;
using TradeJournal.Core.Charts;
using TradeJournal.Core.Demo;
using TradeJournal.Core.Domain;
using TradeJournal.Core.Stats;

// Usage: dotnet run --project tools/TradeJournal.Preview -- <output folder>
// Writes report-dark.svg and report-light.svg: every number and every curve comes from TradeJournal.Core
// on the deterministic demo journal. This is a core report, not a picture of the WPF window.
var output = args.Length > 0 ? args[0] : "docs/media";
Directory.CreateDirectory(output);
var trades = DemoJournal.Generate(180, seed: 7);
foreach (var dark in new[] { true, false })
{
    var svg = Report.Render(trades, dark ? Palette.Dark : Palette.Light);
    var path = Path.Combine(output, dark ? "core-report-dark.svg" : "core-report-light.svg");
    File.WriteAllText(path, svg);
    Console.WriteLine(path);
}

internal sealed record Palette(string Bg, string Card, string Line, string Text, string Dim, string Accent, string Profit, string Loss, string Grid)
{
    public static Palette Dark { get; } = new("#0B0B10", "#15151D", "#262632", "#F2F2F5", "#9A9AAB", "#FF8A3D", "#2FD38A", "#FF5D6C", "#1F1F29");
    public static Palette Light { get; } = new("#F6F6F9", "#FFFFFF", "#E3E3EA", "#15151D", "#5E5E70", "#E8641E", "#0E9F62", "#D93448", "#ECECF1");
}

internal static class Report
{
    private const int W = 1440, H = 1020;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    // 24×24 outline icons, same shapes as the app's Icons.xaml.
    private static readonly Dictionary<string, string> Icons = new()
    {
        ["pnl"] = "M3 17 9 11 13 15 21 7M15 7h6v6",
        ["target"] = "M12 3a9 9 0 1 1 0 18 9 9 0 0 1 0-18zM12 7.5a4.5 4.5 0 1 1 0 9 4.5 4.5 0 0 1 0-9z",
        ["scale"] = "M12 3v18M5 7h14M5 7 2 14h6zM19 7l-3 7h6zM8 21h8",
        ["count"] = "M4 4h16v16H4zM4 10h16M10 10v10",
        ["drawdown"] = "M3 7l6 6 4-4 8 8M15 17h6v-6",
        ["excursion"] = "M12 3v18M8 7l4-4 4 4M8 17l4 4 4-4",
        ["calendar"] = "M3 5h18v16H3zM3 10h18M8 3v4M16 3v4",
        ["tag"] = "M3 12V4h8l10 10-7 7zM7.5 7.5h.1",
    };

    public static string Render(IReadOnlyList<Trade> trades, Palette p)
    {
        var s = JournalStats.Summarize(trades);
        var sb = new StringBuilder();
        sb.Append(Inv, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{W}\" height=\"{H}\" viewBox=\"0 0 {W} {H}\" font-family=\"Segoe UI, Inter, Helvetica, Arial, sans-serif\">");
        sb.Append(Inv, $"<rect width=\"{W}\" height=\"{H}\" fill=\"{p.Bg}\"/>");
        Text(sb, 40, 56, "Trade Journal — core report", 26, p.Text, 600);
        Text(sb, 40, 82, $"Rendered by TradeJournal.Core from the bundled demo journal ({s.Trades} invented trades). Same numbers and chart geometry the desktop dashboard draws; not a screenshot of the window.", 13.5, p.Dim);

        var cur = "USDT";
        (string Label, string Value, string Note, string Icon, int Tone)[] tiles =
        [
            ("Net P&L", Money(s.NetPnl, cur), $"fees {Money(s.Fees, cur)}", "pnl", Math.Sign(s.NetPnl)),
            ("Win rate", $"{s.WinRate * 100:0.0} %", $"{s.Wins} W · {s.Losses} L · {s.Breakeven} BE", "target", 0),
            ("Expectancy", R(s.ExpectancyR), $"{Money(s.Expectancy, cur)} per trade", "scale", Math.Sign(s.ExpectancyR ?? 0)),
            ("Profit factor", $"{s.ProfitFactor:0.00}", $"avg win {Money(s.AverageWin, cur)} · loss {Money(s.AverageLoss, cur)}", "count", 0),
            ("Max drawdown", Money(-s.MaxDrawdown, cur), $"streaks {s.LongestWinStreak} W / {s.LongestLossStreak} L", "drawdown", -1),
            ("MFE / MAE", $"{Money(s.AverageMfe, cur)} / {Money(s.AverageMae, cur)}", $"kept {s.AverageCapture * 100:0} % of the best open profit on winners", "excursion", 0),
        ];
        const double tileW = 444, tileH = 96, gap = 14, top = 110;
        for (var i = 0; i < tiles.Length; i++)
        {
            var x = 40 + (i % 3 * (tileW + gap));
            var y = top + (i / 3 * (tileH + gap));
            Card(sb, x, y, tileW, tileH, p);
            IconChip(sb, x + 16, y + 16, Icons[tiles[i].Icon], p);
            Text(sb, x + 70, y + 32, tiles[i].Label, 12.5, p.Dim);
            Text(sb, x + 70, y + 62, tiles[i].Value, 24, tiles[i].Tone > 0 ? p.Profit : tiles[i].Tone < 0 ? p.Loss : p.Text, 600);
            Text(sb, x + 70, y + 82, tiles[i].Note, 11.5, p.Dim);
        }

        // Equity curve
        var eqTop = top + (2 * (tileH + gap));
        Card(sb, 40, eqTop, 1360, 300, p);
        Heading(sb, 56, eqTop + 30, Icons["pnl"], "Equity curve", "cumulative net P&L after fees", p);
        Equity(sb, JournalStats.EquityCurve(trades), 56, eqTop + 50, 1328, 236, p);

        // Breakdowns
        var bTop = eqTop + 314;
        Card(sb, 40, bTop, 673, 330, p);
        Heading(sb, 56, bTop + 30, Icons["calendar"], "By weekday", "open time, UTC · net · trades · win rate", p);
        Bars(sb, JournalStats.Breakdown(trades, BreakdownBy.Weekday), 56, bTop + 50, 641, p);
        Text(sb, 56, bTop + 270, "Results in R (0.5 R buckets, tails clamped at ±3 R)", 12, p.Dim);
        Histogram(sb, JournalStats.RDistribution(trades), 56, bTop + 280, 641, 40, p);
        Card(sb, 727, bTop, 673, 330, p);
        Heading(sb, 743, bTop + 30, Icons["tag"], "By tag", "setups and mistakes · net · trades · win rate", p);
        Bars(sb, JournalStats.Breakdown(trades, BreakdownBy.Tag).Take(9).ToList(), 743, bTop + 50, 641, p);
        sb.Append("</svg>");
        return sb.ToString();
    }

    private static void Equity(StringBuilder sb, IReadOnlyList<EquityPoint> pts, double left, double top, double width, double height, Palette p)
    {
        const double axis = 52, bottom = 22;
        var values = pts.Select(x => (double)x.Cumulative).ToList();
        var (line, ticks, y) = ChartMath.Polyline(values, left + axis, top, width - axis - 8, height - bottom);
        foreach (var t in ticks)
        {
            var py = y.Map(t);
            sb.Append(Inv, $"<line x1=\"{left + axis:0.#}\" x2=\"{left + width - 8:0.#}\" y1=\"{py:0.#}\" y2=\"{py:0.#}\" stroke=\"{(t == 0 ? p.Dim : p.Grid)}\" stroke-width=\"1\"{(t == 0 ? " stroke-dasharray=\"4 4\"" : string.Empty)}/>");
            Text(sb, left + axis - 8, py + 4, ChartMath.Compact(t), 11, p.Dim, anchor: "end");
        }

        foreach (var i in new[] { 0, pts.Count / 2, pts.Count - 1 })
        {
            Text(sb, Math.Clamp(line[i].X, left + axis + 20, left + width - 30), top + height - 4, pts[i].Time.ToString("dd MMM", Inv), 11, p.Dim, anchor: "middle");
        }

        var color = values[^1] >= 0 ? p.Profit : p.Loss;
        var zero = y.Map(0);
        var poly = string.Join(' ', line.Select(pt => $"{pt.X.ToString("0.#", Inv)},{pt.Y.ToString("0.#", Inv)}"));
        sb.Append(Inv, $"<polygon points=\"{line[0].X:0.#},{zero:0.#} {poly} {line[^1].X:0.#},{zero:0.#}\" fill=\"{color}\" fill-opacity=\"0.12\"/>");
        sb.Append(Inv, $"<polyline points=\"{poly}\" fill=\"none\" stroke=\"{color}\" stroke-width=\"2\" stroke-linejoin=\"round\"/>");
        sb.Append(Inv, $"<circle cx=\"{line[^1].X:0.#}\" cy=\"{line[^1].Y:0.#}\" r=\"3.5\" fill=\"{color}\"/>");
    }

    private static void Bars(StringBuilder sb, IReadOnlyList<BreakdownRow> rows, double left, double top, double width, Palette p)
    {
        const double rowH = 28, keyW = 130, statsW = 150;
        var max = (double)rows.Max(r => Math.Abs(r.NetPnl));
        var scale = rows.Any(r => r.NetPnl < 0) ? new LinearScale(-max, max, left + keyW, left + width - statsW) : new LinearScale(0, max, left + keyW, left + width - statsW);
        var zero = scale.Map(0);
        sb.Append(Inv, $"<line x1=\"{zero:0.#}\" x2=\"{zero:0.#}\" y1=\"{top}\" y2=\"{top + (rows.Count * rowH):0.#}\" stroke=\"{p.Line}\"/>");
        for (var i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            var y0 = top + (i * rowH);
            Text(sb, left, y0 + 18, r.Key, 12.5, p.Text);
            var x = scale.Map((double)r.NetPnl);
            sb.Append(Inv, $"<rect x=\"{Math.Min(x, zero):0.#}\" y=\"{y0 + 7:0.#}\" width=\"{Math.Max(1.5, Math.Abs(x - zero)):0.#}\" height=\"{rowH - 14}\" rx=\"3\" fill=\"{(r.NetPnl >= 0 ? p.Profit : p.Loss)}\"/>");
            Text(sb, left + width, y0 + 18, $"{ChartMath.Compact((double)r.NetPnl)} · {r.Trades} · {r.WinRate * 100:0}%", 12, p.Dim, anchor: "end");
        }
    }

    private static void Histogram(StringBuilder sb, IReadOnlyList<(decimal From, int Count)> buckets, double left, double top, double width, double height, Palette p)
    {
        var slot = width / buckets.Count;
        var max = Math.Max(1, buckets.Max(b => b.Count));
        for (var i = 0; i < buckets.Count; i++)
        {
            var h = height * buckets[i].Count / max;
            sb.Append(Inv, $"<rect x=\"{left + (i * slot) + 2:0.#}\" y=\"{top + height - h:0.#}\" width=\"{slot - 4:0.#}\" height=\"{h:0.#}\" rx=\"2\" fill=\"{(buckets[i].From < 0 ? p.Loss : p.Profit)}\"/>");
        }
    }

    private static void Card(StringBuilder sb, double x, double y, double w, double h, Palette p) =>
        sb.Append(Inv, $"<rect x=\"{x:0.#}\" y=\"{y:0.#}\" width=\"{w:0.#}\" height=\"{h:0.#}\" rx=\"12\" fill=\"{p.Card}\" stroke=\"{p.Line}\"/>");

    private static void IconChip(StringBuilder sb, double x, double y, string path, Palette p)
    {
        sb.Append(Inv, $"<rect x=\"{x:0.#}\" y=\"{y:0.#}\" width=\"40\" height=\"40\" rx=\"11\" fill=\"{p.Accent}\" fill-opacity=\"0.16\"/>");
        sb.Append(Inv, $"<path d=\"{path}\" transform=\"translate({x + 11:0.#} {y + 11:0.#}) scale(0.75)\" fill=\"none\" stroke=\"{p.Accent}\" stroke-width=\"2.2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>");
    }

    private static void Heading(StringBuilder sb, double x, double y, string icon, string title, string note, Palette p)
    {
        sb.Append(Inv, $"<path d=\"{icon}\" transform=\"translate({x:0.#} {y - 14:0.#}) scale(0.75)\" fill=\"none\" stroke=\"{p.Accent}\" stroke-width=\"2.2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>");
        Text(sb, x + 28, y, title, 15, p.Text, 600);
        Text(sb, x + 28 + (title.Length * 8.6) + 12, y, note, 12, p.Dim);
    }

    private static void Text(StringBuilder sb, double x, double y, string text, double size, string color, int weight = 400, string anchor = "start") =>
        sb.Append(Inv, $"<text x=\"{x:0.#}\" y=\"{y:0.#}\" font-size=\"{size}\" fill=\"{color}\" font-weight=\"{weight}\" text-anchor=\"{anchor}\">{WebUtility.HtmlEncode(text)}</text>");

    private static string Money(decimal? v, string cur) => v is { } x ? (x < 0 ? "−" : string.Empty) + Math.Abs(x).ToString("#,0.00", Inv) + " " + cur : "—";

    private static string R(decimal? v) => v is { } x ? (x >= 0 ? "+" : "−") + Math.Abs(x).ToString("0.00", Inv) + " R" : "—";
}
