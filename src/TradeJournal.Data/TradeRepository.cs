using Microsoft.EntityFrameworkCore;
using TradeJournal.Core.Domain;

namespace TradeJournal.Data;

/// <summary>Result of adding a batch of trades.</summary>
public sealed record AddResult(int Added, int Duplicates);

/// <summary>All reads and writes of trades and tags. Each call uses its own short-lived context.</summary>
public sealed class TradeRepository(JournalDatabase database)
{
    /// <summary>
    /// Adds trades that are not in the journal yet. A trade is a duplicate when another one has the same source and
    /// external id, so importing the same export twice is harmless. Tags are matched by normalised name.
    /// </summary>
    public async Task<AddResult> AddAsync(IEnumerable<Trade> trades, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(trades);
        var batch = trades.GroupBy(t => (t.Source, t.ExternalId)).Select(g => g.First()).ToList();
        var total = trades.Count();
        await using var ctx = database.CreateContext();
        var sources = batch.Select(t => t.Source).Distinct().ToList();
        var existing = (await ctx.Trades.AsNoTracking()
                .Where(t => sources.Contains(t.Source))
                .Select(t => new { t.Source, t.ExternalId })
                .ToListAsync(ct).ConfigureAwait(false))
            .Select(x => (x.Source, x.ExternalId))
            .ToHashSet();

        var fresh = batch.Where(t => !existing.Contains((t.Source, t.ExternalId))).ToList();
        var tagCache = await ctx.Tags.ToDictionaryAsync(t => t.Name, ct).ConfigureAwait(false);
        foreach (var trade in fresh)
        {
            trade.Tags = ResolveTags(trade.Tags.Select(t => t.Name), tagCache, ctx);
        }

        ctx.Trades.AddRange(fresh);
        await ctx.SaveChangesAsync(ct).ConfigureAwait(false);
        return new AddResult(fresh.Count, total - fresh.Count);
    }

    public async Task<IReadOnlyList<Trade>> QueryAsync(TradeFilter filter, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        await using var ctx = database.CreateContext();
        IQueryable<Trade> q = ctx.Trades.AsNoTracking().Include(t => t.Tags).Include(t => t.Attachments).AsSplitQuery();
        if (filter.From is { } from)
        {
            q = q.Where(t => t.ClosedAt >= from);
        }

        if (filter.To is { } to)
        {
            q = q.Where(t => t.ClosedAt < to);
        }

        if (!string.IsNullOrWhiteSpace(filter.Symbol))
        {
            var symbol = filter.Symbol.Trim().ToUpperInvariant();
            q = q.Where(t => t.Symbol == symbol);
        }

        if (filter.Side is { } side)
        {
            q = q.Where(t => t.Side == side);
        }

        if (!string.IsNullOrWhiteSpace(filter.Tag))
        {
            var tag = Tag.Normalize(filter.Tag);
            q = q.Where(t => t.Tags.Any(x => x.Name == tag));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = "%" + filter.Search.Trim() + "%";
            q = q.Where(t => EF.Functions.Like(t.Symbol, pattern) || (t.Notes != null && EF.Functions.Like(t.Notes, pattern)));
        }

        return await q.OrderByDescending(t => t.ClosedAt).ToListAsync(ct).ConfigureAwait(false);
    }

    public async Task<Trade?> GetAsync(Guid id, CancellationToken ct = default)
    {
        await using var ctx = database.CreateContext();
        return await ctx.Trades.AsNoTracking().Include(t => t.Tags).Include(t => t.Attachments).FirstOrDefaultAsync(t => t.Id == id, ct).ConfigureAwait(false);
    }

    /// <summary>Saves the fields a user edits by hand: notes, risk, MFE/MAE and the tag set.</summary>
    public async Task UpdateJournalFieldsAsync(Guid id, string? notes, decimal? risk, decimal? mfe, decimal? mae, IEnumerable<string> tags, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(tags);
        await using var ctx = database.CreateContext();
        var trade = await ctx.Trades.Include(t => t.Tags).FirstOrDefaultAsync(t => t.Id == id, ct).ConfigureAwait(false)
            ?? throw new KeyNotFoundException(FormattableString.Invariant($"Trade {id} not found."));
        if (risk is < 0 || mfe is < 0 || mae is < 0)
        {
            throw new ArgumentException("Risk, MFE and MAE are positive amounts.");
        }

        trade.Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        trade.InitialRisk = risk;
        trade.Mfe = mfe;
        trade.Mae = mae;
        var cache = await ctx.Tags.ToDictionaryAsync(t => t.Name, ct).ConfigureAwait(false);
        trade.Tags.Clear();
        trade.Tags.AddRange(ResolveTags(tags, cache, ctx));
        await ctx.SaveChangesAsync(ct).ConfigureAwait(false);
        await RemoveUnusedTagsAsync(ctx, ct).ConfigureAwait(false);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        await using var ctx = database.CreateContext();
        var removed = await ctx.Trades.Where(t => t.Id == id).ExecuteDeleteAsync(ct).ConfigureAwait(false) > 0;
        await RemoveUnusedTagsAsync(ctx, ct).ConfigureAwait(false);
        return removed;
    }

    public async Task<IReadOnlyList<string>> TagNamesAsync(CancellationToken ct = default)
    {
        await using var ctx = database.CreateContext();
        return await ctx.Tags.AsNoTracking().OrderBy(t => t.Name).Select(t => t.Name).ToListAsync(ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<string>> SymbolsAsync(CancellationToken ct = default)
    {
        await using var ctx = database.CreateContext();
        return await ctx.Trades.AsNoTracking().Select(t => t.Symbol).Distinct().OrderBy(s => s).ToListAsync(ct).ConfigureAwait(false);
    }

    private static List<Tag> ResolveTags(IEnumerable<string> names, Dictionary<string, Tag> cache, JournalDbContext ctx)
    {
        var result = new List<Tag>();
        foreach (var name in names.Select(Tag.Normalize).Where(n => n.Length > 0).Distinct(StringComparer.Ordinal))
        {
            if (!cache.TryGetValue(name, out var tag))
            {
                tag = new Tag { Name = name };
                cache[name] = tag;
                ctx.Tags.Add(tag);
            }

            result.Add(tag);
        }

        return result;
    }

    private static Task<int> RemoveUnusedTagsAsync(JournalDbContext ctx, CancellationToken ct) =>
        ctx.Tags.Where(t => !t.Trades.Any()).ExecuteDeleteAsync(ct);
}
