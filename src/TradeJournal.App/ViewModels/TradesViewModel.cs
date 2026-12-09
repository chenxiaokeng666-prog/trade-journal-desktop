using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TradeJournal.App.Services;
using TradeJournal.Core.Domain;
using TradeJournal.Data;

namespace TradeJournal.App.ViewModels;

/// <summary>One line of the trade list.</summary>
public sealed class TradeRow(Trade trade, string currency)
{
    public Trade Trade { get; } = trade;
    public string Symbol => Trade.Symbol;
    public bool IsLong => Trade.Side == TradeSide.Long;
    public string Side => Trade.Side.ToString();
    public string Opened => Trade.OpenedAt.ToLocalTime().ToString("dd MMM yyyy HH:mm", Fmt.Culture);
    public string Hold => Trade.Duration.TotalHours >= 24 ? $"{Trade.Duration.TotalDays:0.0} d" : $"{Trade.Duration.TotalHours:0.0} h";
    public string Entry => Fmt.Price(Trade.EntryPrice);
    public string Exit => Fmt.Price(Trade.ExitPrice);
    public string Net => Fmt.Money(Trade.NetPnl, currency);
    public int Tone => Math.Sign(Trade.NetPnl);
    public string R => Fmt.R(Trade.RMultiple);
    public string Tags => string.Join(", ", Trade.Tags.Select(t => t.Name));
    public bool HasShots => Trade.Attachments.Count > 0;
}

public sealed partial class AttachmentItem(Attachment attachment, string path) : ObservableObject
{
    public Attachment Attachment { get; } = attachment;
    public string Path { get; } = path;
    public string Name => Attachment.OriginalName;
}

/// <summary>Trade list with search and a detail pane for notes, tags, risk, MFE/MAE and screenshots.</summary>
public sealed partial class TradesViewModel(TradeRepository repository, AttachmentStore attachments, Notifier notifier, SettingsStore settings) : ObservableObject
{
    [ObservableProperty]
    private string _search = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    private TradeRow? _selected;

    [ObservableProperty]
    private string _notes = string.Empty;

    [ObservableProperty]
    private string _tagsText = string.Empty;

    [ObservableProperty]
    private string _riskText = string.Empty;

    [ObservableProperty]
    private string _mfeText = string.Empty;

    [ObservableProperty]
    private string _maeText = string.Empty;

    [ObservableProperty]
    private int _count;

    public event EventHandler? Changed;

    public ObservableCollection<TradeRow> Rows { get; } = [];
    public ObservableCollection<AttachmentItem> Shots { get; } = [];
    public bool HasSelection => Selected is not null;

    partial void OnSearchChanged(string value) => _ = LoadAsync();

    partial void OnSelectedChanged(TradeRow? value)
    {
        Shots.Clear();
        if (value is null)
        {
            return;
        }

        var t = value.Trade;
        Notes = t.Notes ?? string.Empty;
        TagsText = string.Join(", ", t.Tags.Select(x => x.Name));
        RiskText = Num(t.InitialRisk);
        MfeText = Num(t.Mfe);
        MaeText = Num(t.Mae);
        foreach (var a in t.Attachments)
        {
            Shots.Add(new AttachmentItem(a, attachments.PathOf(a)));
        }
    }

    public async Task LoadAsync()
    {
        var keep = Selected?.Trade.Id;
        var trades = await repository.QueryAsync(new TradeFilter { Search = string.IsNullOrWhiteSpace(Search) ? null : Search });
        Rows.Clear();
        foreach (var t in trades)
        {
            Rows.Add(new TradeRow(t, settings.Current.Currency));
        }

        Count = Rows.Count;
        Selected = Rows.FirstOrDefault(r => r.Trade.Id == keep) ?? Rows.FirstOrDefault();
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (Selected is null)
        {
            return;
        }

        if (!TryNum(RiskText, out var risk) || !TryNum(MfeText, out var mfe) || !TryNum(MaeText, out var mae))
        {
            notifier.Toast("Risk, MFE and MAE must be positive numbers (or empty).", ToastKind.Error);
            return;
        }

        try
        {
            var tags = TagsText.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries);
            await repository.UpdateJournalFieldsAsync(Selected.Trade.Id, Notes, risk, mfe, mae, tags);
            notifier.Toast("Trade saved.", ToastKind.Success);
            await LoadAsync();
            Changed?.Invoke(this, EventArgs.Empty);
        }
        catch (ArgumentException ex)
        {
            notifier.Toast(ex.Message, ToastKind.Error);
        }
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (Selected is null)
        {
            return;
        }

        var t = Selected.Trade;
        var ok = await notifier.ConfirmAsync(
            "Delete this trade?",
            $"{t.Symbol} {t.Side} closed {t.ClosedAt.ToLocalTime():dd MMM yyyy HH:mm}. Notes, tags and screenshots go with it. Importing the same file again brings the trade back without them.",
            "Delete trade",
            danger: true);
        if (!ok)
        {
            return;
        }

        await repository.DeleteAsync(t.Id);
        notifier.Toast("Trade deleted.", ToastKind.Success);
        await LoadAsync();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Attaches image files (from the picker or dropped on the pane) to the selected trade.</summary>
    public async Task AttachAsync(IEnumerable<string> paths)
    {
        if (Selected is null)
        {
            return;
        }

        var added = 0;
        foreach (var path in paths)
        {
            try
            {
                await attachments.AddAsync(Selected.Trade.Id, path);
                added++;
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException)
            {
                notifier.Toast($"{Path.GetFileName(path)}: {ex.Message}", ToastKind.Error);
            }
        }

        if (added > 0)
        {
            notifier.Toast(added == 1 ? "Screenshot attached." : $"{added} screenshots attached.", ToastKind.Success);
            await LoadAsync();
        }
    }

    [RelayCommand]
    private async Task RemoveShotAsync(AttachmentItem? item)
    {
        if (item is null || !await notifier.ConfirmAsync("Remove screenshot?", item.Name, "Remove", danger: true))
        {
            return;
        }

        await attachments.RemoveAsync(item.Attachment.Id);
        await LoadAsync();
    }

    private static string Num(decimal? v) => v?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty;

    private static bool TryNum(string text, out decimal? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (decimal.TryParse(text.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var v) && v >= 0)
        {
            value = v;
            return true;
        }

        return false;
    }
}
