using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using RacingHUB.Core.Models;
using RacingHUB.Core.Services;
using RacingHUB.Desktop.Services;
using RacingHUB.Desktop.ViewModels;
using RacingHUB.Desktop.Views;

namespace RacingHUB.Desktop;

public partial class App : Application
{
    private MainViewModel? _mainViewModel;
    private MainWindow? _mainWindow;
    private TrayIcon? _trayIcon;
    private bool _isExplicitExit;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            bool startMinimized = desktop.Args?.Any(
                arg => string.Equals(arg, WindowsStartupService.MinimizedArgument, StringComparison.OrdinalIgnoreCase)) == true;

            var configStore = new JsonConfigurationStore();
            var processInspector = new SystemProcessInspector();
            var appController = new SystemAppProcessController();
            var appDiscovery = new LocalAppDiscoveryService();

            _mainViewModel = new MainViewModel(configStore, processInspector, appController, appDiscovery);
            _mainWindow = new MainWindow
            {
                DataContext = _mainViewModel,
                Icon = LoadAppIcon()
            };

            // Respect user's close preference: Ask, Minimize to System Tray, or Exit completely.
            _mainWindow.Closing += async (_, e) =>
            {
                if (_isExplicitExit)
                {
                    return;
                }

                AppCloseBehavior behavior = _mainViewModel.CloseBehavior;
                if (behavior == AppCloseBehavior.ExitApplication)
                {
                    _isExplicitExit = true;
                    desktop.Shutdown();
                    return;
                }

                e.Cancel = true;

                if (behavior == AppCloseBehavior.MinimizeToTray)
                {
                    _mainWindow.Hide();
                    return;
                }

                var prompt = new ClosePromptWindow
                {
                    Icon = LoadAppIcon()
                };
                ClosePromptResult? result = await prompt.ShowDialog<ClosePromptResult?>(_mainWindow);
                if (result?.ChosenBehavior is null)
                {
                    return;
                }

                if (result.RememberChoice)
                {
                    _mainViewModel.SetCloseBehavior(result.ChosenBehavior.Value);
                }

                if (result.ChosenBehavior == AppCloseBehavior.MinimizeToTray)
                {
                    _mainWindow.Hide();
                }
                else if (result.ChosenBehavior == AppCloseBehavior.ExitApplication)
                {
                    _isExplicitExit = true;
                    desktop.Shutdown();
                }
            };

            // Only assign desktop.MainWindow when not starting minimized so Avalonia does not show/render it at boot.
            if (!startMinimized)
            {
                desktop.MainWindow = _mainWindow;
            }

            ConfigureTrayIcon(desktop);

            desktop.ShutdownRequested += (_, _) =>
            {
                _trayIcon?.Dispose();
                if (_mainViewModel is not null)
                {
                    _mainViewModel.DisposeAsync().AsTask().GetAwaiter().GetResult();
                }
            };

            _ = _mainViewModel.InitializeAsync();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void ConfigureTrayIcon(IClassicDesktopStyleApplicationLifetime desktop)
    {
        var openItem = new NativeMenuItem("Abrir RacingHUB");
        openItem.Click += (_, _) => RestoreMainWindow();

        var stopAppsItem = new NativeMenuItem("Cerrar apps lanzadas");
        stopAppsItem.Click += (_, _) => _mainViewModel?.CloseAllLaunchedAppsFromTray();

        var exitItem = new NativeMenuItem("Salir de RacingHUB");
        exitItem.Click += (_, _) =>
        {
            _isExplicitExit = true;
            desktop.Shutdown();
        };

        var menu = new NativeMenu();
        menu.Items.Add(openItem);
        menu.Items.Add(stopAppsItem);
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(exitItem);

        _trayIcon = new TrayIcon
        {
            Icon = LoadAppIcon(),
            ToolTipText = "RacingHUB — Monitor activo",
            Menu = menu,
            IsVisible = true
        };

        _trayIcon.Clicked += (_, _) => RestoreMainWindow();
        TrayIcon.SetIcons(this, [_trayIcon]);
    }

    private static WindowIcon LoadAppIcon()
    {
        using Stream iconStream = AssetLoader.Open(new Uri("avares://RacingHUB/Assets/racinghub.ico"));
        return new WindowIcon(iconStream);
    }

    private void RestoreMainWindow()
    {
        if (_mainWindow is null)
        {
            return;
        }

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && desktop.MainWindow is null)
        {
            desktop.MainWindow = _mainWindow;
        }

        if (!_mainWindow.IsVisible)
        {
            _mainWindow.Show();
        }

        if (_mainWindow.WindowState == WindowState.Minimized)
        {
            _mainWindow.WindowState = WindowState.Normal;
        }

        _mainWindow.Activate();
    }
}