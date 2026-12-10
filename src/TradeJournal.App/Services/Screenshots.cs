using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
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
        // CI desktops are 1024x768 and Windows clamps a window to the screen, which squeezed every page. Lift the
        // limit for this run only so the shots show the real 1440x900 layout.
        HwndSource.FromHwnd(new WindowInteropHelper(window).Handle)?.AddHook(AllowLargerThanScreen);
        window.WindowState = WindowState.Normal;
        window.Left = 0;
        window.Top = 0;
        window.Width = Width;
        window.Height = Height;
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

    private const int Width = 1440;
    private const int Height = 900;
    private const int WmGetMinMaxInfo = 0x0024;

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public Point Reserved;
        public Point MaxSize;
        public Point MaxPosition;
        public Point MinTrackSize;
        public Point MaxTrackSize;
    }

    private static IntPtr AllowLargerThanScreen(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmGetMinMaxInfo)
        {
            var info = Marshal.PtrToStructure<MinMaxInfo>(lParam);
            info.MaxTrackSize.X = Math.Max(info.MaxTrackSize.X, Width * 2);
            info.MaxTrackSize.Y = Math.Max(info.MaxTrackSize.Y, Height * 2);
            Marshal.StructureToPtr(info, lParam, false);
            handled = true;
        }

        return IntPtr.Zero;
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
