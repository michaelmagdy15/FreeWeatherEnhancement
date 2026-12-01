using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using SkyWeave.App.Services;
using SkyWeave.App.ViewModels;
using SkyWeave.App.Views;
using SkyWeave.Core.Services;
using SkyWeave.SimBridge;

namespace SkyWeave.App;

public partial class App : System.Windows.Application
{
    private Mutex? _singleInstanceMutex;
    private ServiceProvider? _serviceProvider;

    private static string CrashLogPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SkyWeave",
        "Logs",
        "crash.log");

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(true, "Global\\SkyWeave_SingleInstance_v1", out var createdNew);
        if (!createdNew)
        {
            MessageBox.Show(
                "SkyWeave is already running. Check your taskbar or system tray.",
                "SkyWeave",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Shutdown(0);
            return;
        }

        DispatcherUnhandledException += (_, args) =>
        {
            LogUnhandled("DispatcherUnhandledException", args.Exception);
            args.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
                LogUnhandled("AppDomain.UnhandledException", ex);
        };
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            LogUnhandled("TaskScheduler.UnobservedTaskException", args.Exception);
            args.SetObserved();
        };

        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<StationFinder>();
        services.AddSingleton<OfflineWeatherService>();
        services.AddSingleton<IOfflineWeatherService>(sp => sp.GetRequiredService<OfflineWeatherService>());
        services.AddSingleton<WeatherEngine>(sp => new WeatherEngine(
            sp.GetRequiredService<StationFinder>(),
            sp.GetRequiredService<IOfflineWeatherService>()));
        services.AddSingleton<SimConnectManager>();
        services.AddSingleton<SettingsStore>();
        services.AddSingleton<SessionLogService>();
        services.AddSingleton<TileCacheService>();
        services.AddSingleton<MainViewModel>(sp => new MainViewModel(
            sp.GetRequiredService<WeatherEngine>(),
            sp.GetRequiredService<SimConnectManager>()));
        services.AddSingleton<MainWindow>();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            _serviceProvider?.Dispose();
        }
        catch { }

        try
        {
            _singleInstanceMutex?.ReleaseMutex();
            _singleInstanceMutex?.Dispose();
        }
        catch { }

        base.OnExit(e);
    }

    private static void LogUnhandled(string source, Exception ex)
    {
        try
        {
            var dir = Path.GetDirectoryName(CrashLogPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            File.AppendAllText(CrashLogPath,
                $"[{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}Z] [{source}] {ex}{Environment.NewLine}");
        }
        catch { }
    }
}
