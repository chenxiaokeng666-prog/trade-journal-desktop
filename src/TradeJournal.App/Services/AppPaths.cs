namespace TradeJournal.App.Services;

/// <summary>Where the journal keeps its files: %LOCALAPPDATA%\TradeJournal unless a folder is given on the command line.</summary>
public sealed class AppPaths
{
    public AppPaths(string? root = null)
    {
        Root = root ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TradeJournal");
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }
    public string Database => Path.Combine(Root, "journal.db");
    public string Attachments => Path.Combine(Root, "attachments");
    public string Secrets => Path.Combine(Root, "secrets");
    public string Settings => Path.Combine(Root, "settings.json");
}
