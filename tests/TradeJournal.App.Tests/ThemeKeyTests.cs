using System.IO;
using System.Xml.Linq;

namespace TradeJournal.App.Tests;

public class ThemeKeyTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    [Fact]
    public void Style_and_icon_keys_never_collide_with_theme_brushes()
    {
        // The theme dictionaries (Dark/Light) are merged after Styles.xaml, so a style that shares a key with a brush
        // is shadowed and WPF throws "'#FF15151D' is not a valid value for property 'Style'" when the window loads.
        var themes = Path.Combine(RepoRoot(), "src", "TradeJournal.App", "Themes");
        var shared = Keys(Path.Combine(themes, "Styles.xaml")).Concat(Keys(Path.Combine(themes, "Icons.xaml"))).ToHashSet();
        foreach (var theme in new[] { "Dark.xaml", "Light.xaml" })
        {
            var clash = Keys(Path.Combine(themes, theme)).Where(shared.Contains).ToList();
            Assert.True(clash.Count == 0, $"{theme} reuses keys from Styles/Icons: {string.Join(", ", clash)}");
        }

        Assert.Equal(Keys(Path.Combine(themes, "Dark.xaml")).Order(), Keys(Path.Combine(themes, "Light.xaml")).Order());
    }

    private static IEnumerable<string> Keys(string file) =>
        XDocument.Load(file).Root!.Elements().Select(e => (string?)e.Attribute(X + "Key")).OfType<string>().Distinct();

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "TradeJournal.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("TradeJournal.sln not found above the test output");
    }
}
