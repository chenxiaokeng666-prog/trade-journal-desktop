using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using TradeJournal.App.Services;
using TradeJournal.App.ViewModels;
using TradeJournal.App.Views;
using TradeJournal.Core.Demo;
using TradeJournal.Core.Import;
using TradeJournal.Data;
using TradeJournal.Exchanges;

namespace TradeJournal.App;

/// <summary>
/// Start-up: parse the command line, open the journal, wire services, show the window.
/// <c>--data &lt;folder&gt;</c> uses another journal folder, <c>--demo</c> fills an empty journal with sample trades,
/// <c>--screenshot &lt;folder&gt;</c> renders every page in both themes to PNG and exits (used by CI).
/// </summary>
public partial class App : Application
{
    private ServiceProvider? _services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var args = CommandLine.Parse(e.Args);
        if (args.Screenshot is null)
        {
            await StartAsync(args);
            return;
        }

        // Unattended screenshot run (CI): any failure must leave a readable trace and a non-zero exit code
        // instead of a silent crash dialog nobody can see.
        DispatcherUnhandledException += (_, ev) =>
        {
            ReportScreenshotFailure(args.Screenshot, ev.Exception);
            ev.Handled = true;
        };
        try
        {
            await StartAsync(args);
        }
        catch (Exception ex)
        {
            ReportScreenshotFailure(args.Screenshot, ex);
        }
    }

    private void ReportScreenshotFailure(string folder, Exception ex)
    {
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "error.txt"), ex.ToString());
        }
        catch (IOException)
        {
            // The exit code below still reports the failure.
        }

        Shutdown(3);
    }

    private async Task StartAsync(CommandLine args)
    {
        var screenshot = args.Screenshot is not null;
        var paths = new AppPaths(screenshot ? Path.Combine(Path.GetTempPath(), "TradeJournal-shots-" + Guid.NewGuid().ToString("N")) : args.DataFolder);

        var settings = new SettingsStore(paths.Settings);
        settings.Load();
        var theme = new ThemeService();
        theme.Apply(screenshot ? AppTheme.Dark : settings.Current.Theme);

        JournalDatabase db;
        try
        {
            db = await JournalDatabase.OpenAsync(paths.Database);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Microsoft.Data.Sqlite.SqliteException)
        {
            if (screenshot)
            {
                throw;
            }

            new StartupErrorWindow(paths.Database, ex.Message).Show();
            return;
        }

        var services = new ServiceCollection()
            .AddSingleton(paths)
            .AddSingleton(settings)
            .AddSingleton(theme)
            .AddSingleton(db)
            .AddSingleton(TimeProvider.System)
            .AddSingleton<TradeRepository>()
            .AddSingleton(sp => new AttachmentStore(db, paths.Attachments))
            .AddSingleton<ImporterRegistry>()
            .AddSingleton<ISecretStore>(_ => new DpapiSecretStore(paths.Secrets))
            .AddSingleton<IHttpClientFactoryLite, SharedHttp>()
            .AddSingleton<Notifier>()
            .AddSingleton<DashboardViewModel>()
            .AddSingleton<TradesViewModel>()
            .AddSingleton<ImportViewModel>()
            .AddSingleton<SettingsViewModel>()
            .AddSingleton<MainViewModel>()
            .BuildServiceProvider();
        _services = services;

        var repo = services.GetRequiredService<TradeRepository>();
        if ((args.Demo || screenshot) && (await repo.QueryAsync(TradeFilter.All)).Count == 0)
        {
            await repo.AddAsync(DemoJournal.Generate(180, seed: 7, start: DateTimeOffset.UtcNow.AddDays(-150)));
        }

        var vm = services.GetRequiredService<MainViewModel>();
        await vm.InitializeAsync();
        await services.GetRequiredService<ImportViewModel>().RefreshSavedKeyAsync();
        var window = new MainWindow { DataContext = vm };
        MainWindow = window;
        window.Show();

        if (screenshot)
        {
            await Screenshots.CaptureAsync(window, vm, theme, args.Screenshot!);
            Shutdown();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }
}

internal sealed record CommandLine(string? DataFolder, bool Demo, string? Screenshot)
{
    public static CommandLine Parse(string[] args)
    {
        string? data = null, shots = null;
        var demo = false;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--data" when i + 1 < args.Length:
                    data = args[++i];
                    break;
                case "--screenshot" when i + 1 < args.Length:
                    shots = args[++i];
                    break;
                case "--demo":
                    demo = true;
                    break;
                default:
                    break;
            }
        }

        return new CommandLine(data, demo, shots);
    }
}
