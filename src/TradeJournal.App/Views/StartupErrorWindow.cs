using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TradeJournal.App.Views;

/// <summary>Shown instead of the main window when the journal file cannot be opened (no MessageBox).</summary>
public sealed class StartupErrorWindow : Window
{
    public StartupErrorWindow(string path, string reason)
    {
        Title = "Trade Journal";
        Width = 520;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = (Brush)Application.Current.FindResource("Bg");
        var close = new Button { Content = "Close", Padding = new Thickness(16, 8, 16, 8), HorizontalAlignment = HorizontalAlignment.Right, IsDefault = true, IsCancel = true };
        close.Click += (_, _) => Application.Current.Shutdown(1);
        Content = new StackPanel
        {
            Margin = new Thickness(24),
            Children =
            {
                new TextBlock { Text = "The journal could not be opened", FontSize = 17, FontWeight = FontWeights.SemiBold, Foreground = (Brush)Application.Current.FindResource("Text") },
                new TextBlock { Text = path, Margin = new Thickness(0, 10, 0, 0), TextWrapping = TextWrapping.Wrap, Foreground = (Brush)Application.Current.FindResource("TextDim") },
                new TextBlock { Text = reason, Margin = new Thickness(0, 6, 0, 18), TextWrapping = TextWrapping.Wrap, Foreground = (Brush)Application.Current.FindResource("Loss") },
                close,
            },
        };
    }
}
