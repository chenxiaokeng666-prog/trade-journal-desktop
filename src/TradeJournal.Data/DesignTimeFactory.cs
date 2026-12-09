using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TradeJournal.Data;

/// <summary>Lets <c>dotnet ef migrations add</c> build the context without the app.</summary>
internal sealed class DesignTimeFactory : IDesignTimeDbContextFactory<JournalDbContext>
{
    public JournalDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<JournalDbContext>().UseSqlite("Data Source=design.db").Options);
}
