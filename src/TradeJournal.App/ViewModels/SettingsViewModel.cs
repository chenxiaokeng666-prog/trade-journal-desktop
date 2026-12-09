using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TradeJournal.App.Services;

namespace TradeJournal.App.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly SettingsStore _store;
    private readonly ThemeService _theme;

    public SettingsViewModel(SettingsStore store, ThemeService theme, AppPaths paths)
    {
        _store = store;
        _theme = theme;
        DataFolder = paths.Root;
        _selectedTheme = store.Current.Theme;
        _zone = TimeZoneInfo.GetSystemTimeZones().FirstOrDefault(z => z.Id == store.Current.TimeZoneId) ?? TimeZoneInfo.Local;
        _currency = store.Current.Currency;
    }

    public event EventHandler? Changed;

    public string DataFolder { get; }
    public IReadOnlyList<AppTheme> Themes { get; } = [AppTheme.Dark, AppTheme.Light, AppTheme.System];
    public IReadOnlyList<TimeZoneInfo> Zones { get; } = TimeZoneInfo.GetSystemTimeZones();
    public IReadOnlyList<string> Currencies { get; } = ["USDT", "USDC", "USD", "EUR"];

    [ObservableProperty]
    private AppTheme _selectedTheme;

    [ObservableProperty]
    private TimeZoneInfo _zone;

    [ObservableProperty]
    private string _currency;

    partial void OnSelectedThemeChanged(AppTheme value)
    {
        _theme.Apply(value);
        Save();
    }

    partial void OnZoneChanged(TimeZoneInfo value) => Save();

    partial void OnCurrencyChanged(string value) => Save();

    [RelayCommand]
    private void ToggleTheme() => SelectedTheme = _theme.IsDark ? AppTheme.Light : AppTheme.Dark;

    [RelayCommand]
    private void OpenDataFolder() => System.Diagnostics.Process.Start("explorer.exe", DataFolder);

    private void Save()
    {
        _store.Save(_store.Current with { Theme = SelectedTheme, TimeZoneId = Zone.Id, Currency = Currency });
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
