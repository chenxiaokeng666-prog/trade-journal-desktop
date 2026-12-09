namespace TradeJournal.Core.Domain;

/// <summary>A free-form label such as <c>breakout</c>, <c>fomo</c> or <c>a+ setup</c>.</summary>
public sealed class Tag
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<Trade> Trades { get; set; } = [];

    /// <summary>Lower-case, trimmed, single spaces. Two tags that normalise the same are the same tag.</summary>
    public static string Normalize(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var parts = name.Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', parts);
    }
}
