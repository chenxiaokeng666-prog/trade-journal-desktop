using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TradeJournal.App.ViewModels;

namespace TradeJournal.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        NavigateCommand = new RelayCommand<string>(p =>
        {
            if (DataContext is MainViewModel vm && Enum.TryParse<Page>(p, out var page))
            {
                vm.Page = page;
            }
        });
        InputBindings.Add(new KeyBinding(NavigateCommand, Key.D1, ModifierKeys.Control) { CommandParameter = nameof(Page.Dashboard) });
        InputBindings.Add(new KeyBinding(NavigateCommand, Key.D2, ModifierKeys.Control) { CommandParameter = nameof(Page.Trades) });
        InputBindings.Add(new KeyBinding(NavigateCommand, Key.D3, ModifierKeys.Control) { CommandParameter = nameof(Page.Import) });
        InputBindings.Add(new KeyBinding(NavigateCommand, Key.D4, ModifierKeys.Control) { CommandParameter = nameof(Page.Settings) });
        DataContextChanged += (_, _) =>
        {
            if (DataContext is MainViewModel vm)
            {
                InputBindings.Add(new KeyBinding(vm.Settings.ToggleThemeCommand, Key.T, ModifierKeys.Control));
                vm.Notifier.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(Notifier.Dialog) && vm.Notifier.Dialog is not null)
                    {
                        // Move focus into the dialog so Enter / Esc / Tab work at once.
                        Dispatcher.BeginInvoke(() => Keyboard.Focus(ConfirmButton), System.Windows.Threading.DispatcherPriority.Input);
                    }
                };
            }
        };
    }

    public IRelayCommand<string> NavigateCommand { get; }
}
