using System.Text.Json;

namespace TradeJournal.App.Services;

public enum AppTheme
{
    Dark,
    Light,
    System,
}

/// <summary>User preferences, saved as JSON next to the journal.</summary>
public sealed record AppSettings
{
    public AppTheme Theme { get; init; } = AppTheme.Dark;

    /// <summary>Windows time zone id used for the weekday and hour breakdowns.</summary>
    public string TimeZoneId { get; init; } = TimeZoneInfo.Local.Id;

    public string Currency { get; init; } = "USDT";
}

public sealed class SettingsStore(string path)
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public AppSettings Current { get; private set; } = new();

    public void Load()
    {
        try
        {
            if (File.Exists(path))
            {
                Current = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), Options) ?? new AppSettings();
            }
        }
        catch (JsonException)
        {
            Current = new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        Current = settings;
        File.WriteAllText(path, JsonSerializer.Serialize(settings, Options));
    }

    public TimeZoneInfo Zone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(Current.TimeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Local;
        }
    }
}
