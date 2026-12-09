using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using TradeJournal.App.ViewModels;

namespace TradeJournal.App.Services;

/// <summary>
/// Renders the real window to PNG for every page in dark and light theme. CI runs this on windows-latest and uploads
/// the files, so the README screenshots are the app itself, not mock-ups.
/// </summary>
internal static class Screenshots
{
    public static async Task CaptureAsync(Window window, MainViewModel vm, ThemeService theme, string folder)
    {
        Directory.CreateDirectory(folder);
        window.Width = 1440;
        window.Height = 900;
        window.WindowState = WindowState.Normal;
        foreach (var dark in new[] { true, false })
        {
            theme.Apply(dark ? AppTheme.Dark : AppTheme.Light);
            foreach (var page in Enum.GetValues<Page>())
            {
                vm.Page = page;
                await Settle(window);
                Save(window, Path.Combine(folder, $"{page.ToString().ToLowerInvariant()}-{(dark ? "dark" : "light")}.png"));
            }
        }
    }

    private static async Task Settle(Window window)
    {
        window.UpdateLayout();
        await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        await Task.Delay(400);
        window.UpdateLayout();
    }

    private static void Save(Window window, string path)
    {
        var root = (FrameworkElement)window.Content;
        var dpi = VisualTreeHelper.GetDpi(root);
        var bmp = new RenderTargetBitmap(
            (int)Math.Ceiling(root.ActualWidth * dpi.DpiScaleX),
            (int)Math.Ceiling(root.ActualHeight * dpi.DpiScaleY),
            dpi.PixelsPerInchX,
            dpi.PixelsPerInchY,
            PixelFormats.Pbgra32);
        bmp.Render(root);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        using var file = File.Create(path);
        encoder.Save(file);
    }
}
