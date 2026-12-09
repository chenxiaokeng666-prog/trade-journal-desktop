using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using TradeJournal.App.ViewModels;

namespace TradeJournal.App.Views;

public partial class ImportView : UserControl
{
    public ImportView() => InitializeComponent();

    private ImportViewModel Vm => (ImportViewModel)DataContext;

    private void OnSecretChanged(object sender, RoutedEventArgs e) => Vm.ApiSecret = Secret.Password;

    private async void OnBrowse(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Choose an exchange export", Filter = "CSV files|*.csv;*.txt|All files|*.*" };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true)
        {
            await Vm.PreviewAsync(dialog.FileName);
        }
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        var ok = e.Data.GetDataPresent(DataFormats.FileDrop);
        e.Effects = ok ? DragDropEffects.Copy : DragDropEffects.None;
        DropZone.BorderBrush = (System.Windows.Media.Brush)FindResource(ok ? "Accent" : "Line");
        e.Handled = true;
    }

    private void OnDragLeave(object sender, DragEventArgs e) => DropZone.BorderBrush = (System.Windows.Media.Brush)FindResource("Line");

    private async void OnDrop(object sender, DragEventArgs e)
    {
        OnDragLeave(sender, e);
        if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files)
        {
            await Vm.PreviewAsync(files[0]);
        }
    }
}
