using System.Collections.ObjectModel;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TradeJournal.Core.Import;
using TradeJournal.Data;
using TradeJournal.Exchanges;

namespace TradeJournal.App.ViewModels;

/// <summary>CSV import with a preview step, and the optional read-only exchange download.</summary>
public sealed partial class ImportViewModel(TradeRepository repository, ImporterRegistry registry, ISecretStore secrets, IHttpClientFactoryLite http, Notifier notifier, TimeProvider clock) : ObservableObject, IDisposable
{
    private ImportOutcome? _pending;
    private CancellationTokenSource? _cts;

    [ObservableProperty]
    private string? _fileName;

    [ObservableProperty]
    private string _formatName = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CommitCommand))]
    private int _previewCount;

    [ObservableProperty]
    private string _previewNote = string.Empty;

    [ObservableProperty]
    private string _exchange = "bybit";

    [ObservableProperty]
    private string _apiKey = string.Empty;

    [ObservableProperty]
    private string _symbols = "BTCUSDT, ETHUSDT";

    [ObservableProperty]
    private int _days = 30;

    [ObservableProperty]
    private bool _remember = true;

    [ObservableProperty]
    private bool _hasSavedKey;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchCommand))]
    private bool _isBusy;

    [ObservableProperty]
    private string _progress = string.Empty;

    /// <summary>Set by the view from its PasswordBox; never bound or logged.</summary>
    public string ApiSecret { private get; set; } = string.Empty;

    public event EventHandler? Imported;

    public IReadOnlyList<string> Formats { get; } = registry.Importers.Select(i => i.DisplayName).ToList();
    public IReadOnlyList<string> Exchanges { get; } = ["bybit", "binance"];
    public IReadOnlyList<int> DayChoices { get; } = [7, 30, 90, 180];
    public ObservableCollection<ImportIssue> Issues { get; } = [];

    partial void OnExchangeChanged(string value) => _ = RefreshSavedKeyAsync();

    public async Task RefreshSavedKeyAsync()
    {
        var saved = await secrets.LoadCredentialsAsync(Exchange);
        HasSavedKey = saved is not null;
        ApiKey = saved is null ? string.Empty : ExchangeCredentials.Mask(saved.ApiKey);
    }

    /// <summary>Reads and previews a CSV file. Nothing is written until <see cref="CommitCommand"/>.</summary>
    public async Task PreviewAsync(string path)
    {
        try
        {
            await using var stream = File.OpenRead(path);
            var table = await CsvTable.LoadAsync(stream);
            var importer = registry.Detect(table);
            if (importer is null)
            {
                Reset();
                notifier.Toast("This file does not look like a supported export. Columns: " + string.Join(", ", table.Headers.Take(8)), ToastKind.Error);
                return;
            }

            _pending = importer.Read(table);
            FileName = Path.GetFileName(path);
            FormatName = importer.DisplayName;
            PreviewCount = _pending.Trades.Count;
            PreviewNote = _pending.StillOpen.Count == 0
                ? $"{_pending.Issues.Count} rows skipped."
                : $"{_pending.Issues.Count} rows skipped. Still open at the end of the file: {string.Join(", ", _pending.StillOpen)}.";
            Issues.Clear();
            foreach (var i in _pending.Issues.Take(50))
            {
                Issues.Add(i);
            }
        }
        catch (IOException ex)
        {
            notifier.Toast("Could not read the file: " + ex.Message, ToastKind.Error);
        }
    }

    [RelayCommand(CanExecute = nameof(CanCommit))]
    private async Task CommitAsync()
    {
        if (_pending is null)
        {
            return;
        }

        var result = await repository.AddAsync(_pending.Trades);
        notifier.Toast($"Imported {result.Added} trades, {result.Duplicates} already in the journal.", ToastKind.Success);
        Reset();
        Imported?.Invoke(this, EventArgs.Empty);
    }

    private bool CanCommit() => PreviewCount > 0;

    [RelayCommand(CanExecute = nameof(CanFetch))]
    private async Task FetchAsync()
    {
        var credentials = await CredentialsAsync();
        if (credentials is null)
        {
            notifier.Toast("Enter a read-only API key and secret first.", ToastKind.Error);
            return;
        }

        IsBusy = true;
        _cts = new CancellationTokenSource();
        try
        {
            var now = clock.GetUtcNow();
            IExchangeHistory source = Exchange == "binance"
                ? new BinanceHistory(http.Create(BinanceHistory.DefaultBaseUrl), credentials)
                : new BybitHistory(http.Create(BybitHistory.DefaultBaseUrl), credentials);
            var symbols = Symbols.Split([',', ' ', ';'], StringSplitOptions.RemoveEmptyEntries);
            var progress = new Progress<ImportProgress>(p => Progress = $"Fetching {p.WindowStart:dd MMM} – {p.WindowEnd:dd MMM} · {p.TradesSoFar} trades so far");
            var trades = await source.ClosedTradesAsync(now.AddDays(-Days), now, Exchange == "binance" ? symbols : [], progress, _cts.Token);
            var result = await repository.AddAsync(trades);
            if (Remember && !HasSavedKey)
            {
                await secrets.SaveCredentialsAsync(Exchange, credentials);
                await RefreshSavedKeyAsync();
            }

            notifier.Toast($"{Exchange}: {result.Added} new trades, {result.Duplicates} already in the journal.", ToastKind.Success);
            Imported?.Invoke(this, EventArgs.Empty);
        }
        catch (OperationCanceledException)
        {
            notifier.Toast("Download cancelled.");
        }
        catch (Exception ex) when (ex is ExchangeException or HttpRequestException)
        {
            notifier.Toast(ex.Message, ToastKind.Error);
        }
        finally
        {
            IsBusy = false;
            Progress = string.Empty;
            _cts.Dispose();
            _cts = null;
        }
    }

    private bool CanFetch() => !IsBusy;

    [RelayCommand]
    private void CancelFetch() => _cts?.Cancel();

    [RelayCommand]
    private async Task ForgetKeyAsync()
    {
        if (!await notifier.ConfirmAsync("Forget the saved key?", $"The encrypted {Exchange} key is deleted from this PC. Trades already imported stay.", "Forget key", danger: true))
        {
            return;
        }

        await secrets.DeleteAsync("exchange-" + Exchange);
        await RefreshSavedKeyAsync();
        notifier.Toast("Key removed.", ToastKind.Success);
    }

    private async Task<ExchangeCredentials?> CredentialsAsync()
    {
        if (HasSavedKey && string.IsNullOrEmpty(ApiSecret))
        {
            return await secrets.LoadCredentialsAsync(Exchange);
        }

        return string.IsNullOrWhiteSpace(ApiKey) || string.IsNullOrWhiteSpace(ApiSecret) ? null : new ExchangeCredentials(ApiKey.Trim(), ApiSecret.Trim());
    }

    public void Dispose() => _cts?.Dispose();

    private void Reset()
    {
        _pending = null;
        FileName = null;
        FormatName = string.Empty;
        PreviewCount = 0;
        PreviewNote = string.Empty;
        Issues.Clear();
    }
}

/// <summary>Creates HttpClients with a base address; one shared handler.</summary>
public interface IHttpClientFactoryLite
{
    HttpClient Create(string baseUrl);
}

public sealed class SharedHttp : IHttpClientFactoryLite, IDisposable
{
    private readonly SocketsHttpHandler _handler = new() { PooledConnectionLifetime = TimeSpan.FromMinutes(5) };

    public HttpClient Create(string baseUrl) => new(_handler, disposeHandler: false) { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(30) };

    public void Dispose() => _handler.Dispose();
}
