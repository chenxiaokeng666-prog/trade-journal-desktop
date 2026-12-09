using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TradeJournal.Core.Domain;

namespace TradeJournal.Data;

/// <summary>
/// The journal database. Money stays <see cref="decimal"/> (stored as TEXT, exact); times are stored as
/// <see cref="DateTimeOffsetToBinaryConverter"/> integers so SQLite can sort and filter them. Aggregates are computed in
/// memory by <c>JournalStats</c>, never in SQL. See ADR 0003.
/// </summary>
public sealed class JournalDbContext(DbContextOptions<JournalDbContext> options) : DbContext(options)
{
    public DbSet<Trade> Trades => Set<Trade>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<Attachment> Attachments => Set<Attachment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        var time = new DateTimeOffsetToBinaryConverter();

        modelBuilder.Entity<Trade>(e =>
        {
            e.ToTable("trades");
            e.HasKey(t => t.Id);
            e.Property(t => t.Source).HasMaxLength(64).IsRequired();
            e.Property(t => t.ExternalId).HasMaxLength(128).IsRequired();
            e.Property(t => t.Symbol).HasMaxLength(32).IsRequired();
            e.Property(t => t.Side).HasConversion<string>().HasMaxLength(8);
            e.Property(t => t.OpenedAt).HasConversion(time);
            e.Property(t => t.ClosedAt).HasConversion(time);
            e.Property(t => t.Notes).HasMaxLength(20_000);
            e.Ignore(t => t.NetPnl);
            e.Ignore(t => t.RMultiple);
            e.Ignore(t => t.Duration);
            e.Ignore(t => t.Capture);
            e.Ignore(t => t.Outcome);
            e.HasIndex(t => new { t.Source, t.ExternalId }).IsUnique();
            e.HasIndex(t => t.ClosedAt);
            e.HasIndex(t => t.Symbol);
            e.HasMany(t => t.Tags).WithMany(t => t.Trades).UsingEntity(j => j.ToTable("trade_tags"));
            e.HasMany(t => t.Attachments).WithOne().HasForeignKey(a => a.TradeId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Tag>(e =>
        {
            e.ToTable("tags");
            e.Property(t => t.Name).HasMaxLength(64).IsRequired();
            e.HasIndex(t => t.Name).IsUnique();
        });

        modelBuilder.Entity<Attachment>(e =>
        {
            e.ToTable("attachments");
            e.Property(a => a.OriginalName).HasMaxLength(260).IsRequired();
            e.Property(a => a.StoredName).HasMaxLength(96).IsRequired();
            e.Property(a => a.AddedAt).HasConversion(time);
        });
    }
}
