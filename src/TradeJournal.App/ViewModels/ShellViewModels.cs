using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TradeJournal.App.ViewModels;

public enum ToastKind
{
    Info,
    Success,
    Error,
}

public sealed partial class ToastViewModel(string text, ToastKind kind) : ObservableObject
{
    public string Text { get; } = text;
    public ToastKind Kind { get; } = kind;
}

/// <summary>
/// The in-app confirmation dialog. The app never uses MessageBox: the dialog is an overlay inside the main window,
/// keyboard reachable (Enter confirms, Esc cancels) and themed with the rest of the UI.
/// </summary>
public sealed partial class DialogViewModel : ObservableObject
{
    private readonly TaskCompletionSource<bool> _result = new();

    public DialogViewModel(string title, string message, string confirmText, bool danger)
    {
        Title = title;
        Message = message;
        ConfirmText = confirmText;
        IsDanger = danger;
    }

    public string Title { get; }
    public string Message { get; }
    public string ConfirmText { get; }
    public bool IsDanger { get; }
    public Task<bool> Result => _result.Task;

    [RelayCommand]
    private void Confirm() => _result.TrySetResult(true);

    [RelayCommand]
    private void Cancel() => _result.TrySetResult(false);
}

/// <summary>Dialogs and toasts for every page.</summary>
public sealed partial class Notifier : ObservableObject
{
    [ObservableProperty]
    private DialogViewModel? _dialog;

    public ObservableCollection<ToastViewModel> Toasts { get; } = [];

    public async Task<bool> ConfirmAsync(string title, string message, string confirmText, bool danger = false)
    {
        var dialog = new DialogViewModel(title, message, confirmText, danger);
        Dialog = dialog;
        try
        {
            return await dialog.Result;
        }
        finally
        {
            Dialog = null;
        }
    }

    public void Toast(string text, ToastKind kind = ToastKind.Info)
    {
        var toast = new ToastViewModel(text, kind);
        Toasts.Add(toast);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(kind == ToastKind.Error ? 7 : 4) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            Toasts.Remove(toast);
        };
        timer.Start();
    }
}

public enum Page
{
    Dashboard,
    Trades,
    Import,
    Settings,
}

public sealed partial class MainViewModel : ObservableObject
{
    public MainViewModel(Notifier notifier, DashboardViewModel dashboard, TradesViewModel trades, ImportViewModel import, SettingsViewModel settings)
    {
        Notifier = notifier;
        Dashboard = dashboard;
        Trades = trades;
        Import = import;
        Settings = settings;
        _current = dashboard;
        import.Imported += async (_, _) =>
        {
            await Dashboard.LoadAsync();
            await Trades.LoadAsync();
        };
        trades.Changed += async (_, _) => await Dashboard.LoadAsync();
        settings.Changed += async (_, _) => await Dashboard.LoadAsync();
    }

    public Notifier Notifier { get; }
    public DashboardViewModel Dashboard { get; }
    public TradesViewModel Trades { get; }
    public ImportViewModel Import { get; }
    public SettingsViewModel Settings { get; }

    [ObservableProperty]
    private object _current;

    [ObservableProperty]
    private Page _page;

    public string Version { get; } = "v" + (typeof(MainViewModel).Assembly.GetName().Version?.ToString(3) ?? "1.0.0");

    partial void OnPageChanged(Page value) => Current = value switch
    {
        Page.Trades => Trades,
        Page.Import => Import,
        Page.Settings => Settings,
        _ => Dashboard,
    };

    public async Task InitializeAsync()
    {
        await Dashboard.LoadAsync();
        await Trades.LoadAsync();
    }
}
