using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using TradeJournal.App.ViewModels;
using TradeJournal.Data;

namespace TradeJournal.App.Views;

public partial class TradesView : UserControl
{
    public TradesView() => InitializeComponent();

    private TradesViewModel Vm => (TradesViewModel)DataContext;

    private async void OnAddShot(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Attach screenshots",
            Multiselect = true,
            Filter = "Images|" + string.Join(';', AttachmentStore.AllowedExtensions.Select(x => "*" + x)),
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true)
        {
            await Vm.AttachAsync(dialog.FileNames);
        }
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
        {
            await Vm.AttachAsync(files);
        }
    }
}
