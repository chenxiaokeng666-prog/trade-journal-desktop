using System.Windows;
using Microsoft.Win32;

namespace TradeJournal.App.Services;

/// <summary>Switches WPF's Fluent theme (ThemeMode) and the app's own colour dictionary together.</summary>
public sealed class ThemeService
{
    public bool IsDark { get; private set; } = true;

    public void Apply(AppTheme theme)
    {
        IsDark = theme switch
        {
            AppTheme.Light => false,
            AppTheme.Dark => true,
            _ => SystemUsesDark(),
        };

        var app = Application.Current;
        app.ThemeMode = IsDark ? ThemeMode.Dark : ThemeMode.Light;
        var colors = new ResourceDictionary { Source = new Uri(IsDark ? "Themes/Dark.xaml" : "Themes/Light.xaml", UriKind.Relative) };
        var merged = app.Resources.MergedDictionaries;
        var old = merged.FirstOrDefault(d => d.Source?.OriginalString is "Themes/Dark.xaml" or "Themes/Light.xaml");
        if (old is not null)
        {
            merged.Remove(old);
        }

        merged.Add(colors);
    }

    private static bool SystemUsesDark()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
    }
}
