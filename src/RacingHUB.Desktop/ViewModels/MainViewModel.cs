using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RacingHUB.Core.Abstractions;
using RacingHUB.Core.Catalog;
using RacingHUB.Core.Models;
using RacingHUB.Core.Services;
using RacingHUB.Desktop.Services;

namespace RacingHUB.Desktop.ViewModels;

public sealed partial class MainViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly IConfigurationStore? _configStore;
    private readonly SimulatorMonitorService? _monitorService;
    private readonly IAppDiscoveryService? _appDiscovery;
    private HubConfiguration _configuration;
    private bool _suppressSettingsSync;

    /// <summary>
    /// Parameterless constructor used by the Avalonia XAML designer previewer.
    /// </summary>
    public MainViewModel()
    {
        _configuration = DefaultSimulators.CreateInitialConfiguration();
        PopulateFromConfiguration(_configuration);
        StatusMessage = "Vista previa de diseño";
    }

    public MainViewModel(
        IConfigurationStore configStore,
        IProcessInspector processInspector,
        IAppProcessController appController,
        IAppDiscoveryService? appDiscovery = null)
    {
        _configStore = configStore;
        _appDiscovery = appDiscovery;
        _configuration = DefaultSimulators.CreateInitialConfiguration();
        _monitorService = new SimulatorMonitorService(processInspector, appController, _configuration);
        SubscribeMonitorEvents(_monitorService);
    }

    public ObservableCollection<SimulatorItemViewModel> Simulators { get; } = [];

    public ObservableCollection<CompanionAppItemViewModel> CompanionApps { get; } = [];

    public ObservableCollection<SuggestedAppItemViewModel> SuggestedApps { get; } = [];

    [ObservableProperty]
    private SimulatorItemViewModel? _selectedSimulator;

    [ObservableProperty]
    private string _statusMessage = "Monitor activo — esperando simulador...";

    [ObservableProperty]
    private bool _isMonitorActive;

    [ObservableProperty]
    private bool _isScanningApps;

    [ObservableProperty]
    private bool _isOptionsViewOpen;

    [ObservableProperty]
    private int _selectedCloseBehaviorIndex;

    [ObservableProperty]
    private bool _startWithWindows;

    [ObservableProperty]
    private bool _startWithWindowsMinimized = true;

    [ObservableProperty]
    private bool _playSoundOnAppsLaunched = true;

    public AppCloseBehavior CloseBehavior => _configuration.CloseBehavior;

    public bool HasCompanionApps => CompanionApps.Count > 0;

    public bool ShowEmptyAppsState => CompanionApps.Count == 0;

    public bool HasSuggestedApps => SuggestedApps.Count > 0;

    public bool IsGameProfileVisible => !IsOptionsViewOpen && SelectedSimulator is not null;

    public string CacheSummaryText => _configuration.HasCompletedInitialAppScan
        ? $"Escaneo inicial completado · {_configuration.CachedDiscoveredApps.Count} ruta(s) en caché (0% uso de disco al arrancar)."
        : "Escaneo inicial pendiente.";

    public string ScanButtonText => IsScanningApps
        ? "Escaneando discos..."
        : "Re-escanear todos los discos";

    public async Task InitializeAsync()
    {
        if (_configStore is null || _monitorService is null)
        {
            return;
        }

        _configuration = await _configStore.LoadAsync();
        PopulateFromConfiguration(_configuration);

        if (_configuration.StartWithWindows)
        {
            WindowsStartupService.ApplyStartupSetting(
                _configuration.StartWithWindows,
                _configuration.StartWithWindowsMinimized);
        }

        _monitorService.UpdateConfiguration(_configuration);
        _monitorService.Start();
        IsMonitorActive = _monitorService.IsRunning;

        if (_configuration.HasCompletedInitialAppScan)
        {
            PopulateSuggestedAppsFromCache();
            StatusMessage = "Monitor activo — esperando simulador...";
            return;
        }

        StatusMessage = "Primer arranque — buscando apps de simracing en tus discos...";
        await ScanForAppsAsync();
    }

    partial void OnSelectedSimulatorChanged(SimulatorItemViewModel? value)
    {
        if (value is not null && IsOptionsViewOpen)
        {
            IsOptionsViewOpen = false;
        }

        OnPropertyChanged(nameof(IsGameProfileVisible));
        SyncAppCheckboxesForSelectedSimulator();
    }

    partial void OnIsOptionsViewOpenChanged(bool value)
    {
        OnPropertyChanged(nameof(IsGameProfileVisible));
    }

    partial void OnIsScanningAppsChanged(bool value)
    {
        OnPropertyChanged(nameof(ScanButtonText));
    }

    partial void OnSelectedCloseBehaviorIndexChanged(int value)
    {
        if (_suppressSettingsSync)
        {
            return;
        }

        AppCloseBehavior behavior = value switch
        {
            1 => AppCloseBehavior.MinimizeToTray,
            2 => AppCloseBehavior.ExitApplication,
            _ => AppCloseBehavior.Ask
        };

        if (_configuration.CloseBehavior == behavior)
        {
            return;
        }

        _configuration.CloseBehavior = behavior;
        OnPropertyChanged(nameof(CloseBehavior));
        PersistConfigurationFireAndForget();
    }

    partial void OnStartWithWindowsChanged(bool value)
    {
        if (_suppressSettingsSync)
        {
            return;
        }

        _configuration.StartWithWindows = value;
        bool applied = WindowsStartupService.ApplyStartupSetting(value, StartWithWindowsMinimized);
        PersistConfigurationFireAndForget();

        StatusMessage = value
            ? (applied ? "RacingHUB se iniciará automáticamente con Windows." : "Inicio con Windows guardado (se aplicará en RacingHUB.exe).")
            : "Inicio automático con Windows desactivado.";
    }

    partial void OnStartWithWindowsMinimizedChanged(bool value)
    {
        if (_suppressSettingsSync)
        {
            return;
        }

        _configuration.StartWithWindowsMinimized = value;
        if (StartWithWindows)
        {
            WindowsStartupService.ApplyStartupSetting(true, value);
        }

        PersistConfigurationFireAndForget();
        StatusMessage = value
            ? "Inicio con Windows configurado en modo minimizado (bandeja)."
            : "Inicio con Windows configurado con ventana visible.";
    }

    partial void OnPlaySoundOnAppsLaunchedChanged(bool value)
    {
        if (_suppressSettingsSync)
        {
            return;
        }

        _configuration.PlaySoundOnAppsLaunched = value;
        PersistConfigurationFireAndForget();
        if (value)
        {
            LaunchSoundPlayer.PlaySuccessChime();
        }
    }

    public void SetCloseBehavior(AppCloseBehavior behavior)
    {
        _configuration.CloseBehavior = behavior;
        SelectedCloseBehaviorIndex = (int)behavior;
        OnPropertyChanged(nameof(CloseBehavior));
        PersistConfigurationFireAndForget();
    }

    [RelayCommand]
    private void ToggleOptionsView()
    {
        IsOptionsViewOpen = !IsOptionsViewOpen;
    }

    [RelayCommand]
    private async Task LaunchSelectedSimulatorAppsAsync()
    {
        if (SelectedSimulator is null || _monitorService is null)
        {
            return;
        }

        SimulatorItemViewModel targetSim = SelectedSimulator;
        if (targetSim.Model.EnabledAppIds.Count == 0)
        {
            StatusMessage = $"No hay apps marcadas para {targetSim.DisplayName}.";
            return;
        }

        StatusMessage = $"Lanzando apps de {targetSim.DisplayName}...";
        int launched = await Task.Run(() => _monitorService.LaunchProfileAppsManually(targetSim.Model));
        StatusMessage = launched > 0
            ? $"{launched} app(s) lanzadas para {targetSim.DisplayName}."
            : $"Las apps de {targetSim.DisplayName} ya estaban abiertas o no se encontró el .exe.";
    }

    [RelayCommand]
    private async Task StopSelectedSimulatorAppsAsync()
    {
        if (SelectedSimulator is null || _monitorService is null)
        {
            return;
        }

        SimulatorItemViewModel targetSim = SelectedSimulator;
        StatusMessage = $"Cerrando apps de {targetSim.DisplayName}...";
        int closed = await Task.Run(() => _monitorService.StopProfileAppsManually(targetSim.Model));
        StatusMessage = closed > 0
            ? $"{closed} app(s) cerradas/finalizadas."
            : $"No había apps activas que detener para {targetSim.DisplayName}.";
    }

    [RelayCommand]
    private void RemoveCompanionApp(CompanionAppItemViewModel? appVm)
    {
        if (appVm is null)
        {
            return;
        }

        _configuration.CompanionApps.RemoveAll(a => a.Id == appVm.Id);
        foreach (SimulatorProfile sim in _configuration.Simulators)
        {
            sim.EnabledAppIds.Remove(appVm.Id);
        }

        CompanionApps.Remove(appVm);
        RefreshAllSimulatorCounts();
        NotifyAppsCollectionChanged();
        PersistConfigurationFireAndForget();
        StatusMessage = $"App '{appVm.Name}' eliminada del catálogo.";
    }

    public void AddCompanionApp(string executablePath, string? customName = null)
    {
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            return;
        }

        string displayName = string.IsNullOrWhiteSpace(customName)
            ? Path.GetFileNameWithoutExtension(executablePath)
            : customName.Trim();

        var app = new CompanionApp
        {
            Name = displayName,
            ExecutablePath = executablePath,
            StartMinimized = true,
            ForceKillOnClose = true
        };

        _configuration.CompanionApps.Add(app);

        var vm = new CompanionAppItemViewModel(app, OnAppToggledForSelectedSimulator, OnConfigurationMutated);
        if (SelectedSimulator is not null)
        {
            SelectedSimulator.Model.EnabledAppIds.Add(app.Id);
            vm.SetSelectionSilently(true);
            SelectedSimulator.RefreshLinkedAppsCount();
        }

        CompanionApps.Add(vm);
        NotifyAppsCollectionChanged();
        PersistConfigurationFireAndForget();
        StatusMessage = $"App '{displayName}' añadida y vinculada.";
    }

    [RelayCommand]
    private async Task ScanForAppsAsync()
    {
        if (_appDiscovery is null || IsScanningApps)
        {
            return;
        }

        IsScanningApps = true;
        StatusMessage = "Escaneando discos en busca de apps de simracing...";
        try
        {
            IReadOnlyList<DiscoveredApp> discovered = await _appDiscovery.ScanInstalledAppsAsync();

            _configuration.CachedDiscoveredApps.Clear();
            _configuration.CachedDiscoveredApps.AddRange(discovered);
            _configuration.HasCompletedInitialAppScan = true;
            PersistConfigurationFireAndForget();

            PopulateSuggestedAppsFromCache();
            OnPropertyChanged(nameof(CacheSummaryText));

            StatusMessage = SuggestedApps.Count > 0
                ? $"Escaneo completado — {SuggestedApps.Count} app(s) nuevas detectadas y guardadas en caché."
                : "Escaneo completado — caché de rutas actualizada.";
        }
        finally
        {
            IsScanningApps = false;
        }
    }

    private void PopulateSuggestedAppsFromCache()
    {
        HashSet<string> existingPaths = _configuration.CompanionApps
            .Select(a => a.ExecutablePath)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        SuggestedApps.Clear();
        foreach (DiscoveredApp item in _configuration.CachedDiscoveredApps)
        {
            if (existingPaths.Contains(item.ExecutablePath))
            {
                continue;
            }

            if (!File.Exists(item.ExecutablePath))
            {
                continue;
            }

            SuggestedApps.Add(new SuggestedAppItemViewModel(item));
        }

        OnPropertyChanged(nameof(HasSuggestedApps));
        OnPropertyChanged(nameof(CacheSummaryText));
    }

    [RelayCommand]
    private void AcceptSuggestedApp(SuggestedAppItemViewModel? suggestion)
    {
        if (suggestion is null)
        {
            return;
        }

        AddCompanionApp(suggestion.ExecutablePath, suggestion.DisplayName);
        SuggestedApps.Remove(suggestion);
        OnPropertyChanged(nameof(HasSuggestedApps));
    }

    public void AddCustomSimulator(string executablePath, string? customDisplayName = null)
    {
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            return;
        }

        int lastSeparator = executablePath.LastIndexOfAny(['\\', '/']);
        string fileName = lastSeparator >= 0 ? executablePath[(lastSeparator + 1)..] : executablePath;
        string processName = Path.GetFileNameWithoutExtension(fileName);

        if (string.IsNullOrWhiteSpace(processName))
        {
            return;
        }

        string displayName = string.IsNullOrWhiteSpace(customDisplayName)
            ? processName
            : customDisplayName.Trim();

        var profile = new SimulatorProfile
        {
            Id = $"custom-{Guid.NewGuid():N}",
            DisplayName = displayName,
            ProcessNames = [processName],
            CloseAppsOnExit = true,
            IsEnabled = true
        };

        _configuration.Simulators.Add(profile);
        var simVm = new SimulatorItemViewModel(profile, OnConfigurationMutated);
        simVm.RefreshLinkedAppsCount();
        Simulators.Add(simVm);
        SelectedSimulator = simVm;

        OnConfigurationMutated();
        StatusMessage = $"Juego '{displayName}' añadido ({processName}.exe).";
    }

    [RelayCommand]
    private void RemoveSelectedSimulator()
    {
        if (SelectedSimulator is null)
        {
            return;
        }

        SimulatorItemViewModel toRemove = SelectedSimulator;
        _configuration.Simulators.RemoveAll(s => s.Id == toRemove.Id);
        Simulators.Remove(toRemove);
        SelectedSimulator = Simulators.FirstOrDefault();

        OnConfigurationMutated();
        StatusMessage = $"Juego '{toRemove.DisplayName}' eliminado.";
    }

    public void MoveSimulator(int fromIndex, int toIndex)
    {
        if (fromIndex == toIndex ||
            fromIndex < 0 || fromIndex >= Simulators.Count ||
            toIndex < 0 || toIndex >= Simulators.Count)
        {
            return;
        }

        Simulators.Move(fromIndex, toIndex);

        if (fromIndex < _configuration.Simulators.Count && toIndex < _configuration.Simulators.Count)
        {
            SimulatorProfile profile = _configuration.Simulators[fromIndex];
            _configuration.Simulators.RemoveAt(fromIndex);
            _configuration.Simulators.Insert(toIndex, profile);
        }
    }

    public void CommitSimulatorOrder()
    {
        OnConfigurationMutated();
        StatusMessage = "Orden de simuladores guardado.";
    }

    public void CloseAllLaunchedAppsFromTray()
    {
        if (_monitorService is null)
        {
            return;
        }

        _monitorService.CloseAllLaunchedApps();
        StatusMessage = "Apps lanzadas cerradas desde la bandeja del sistema.";
    }

    private void PopulateFromConfiguration(HubConfiguration config)
    {
        Simulators.Clear();
        foreach (SimulatorProfile sim in config.Simulators)
        {
            var simVm = new SimulatorItemViewModel(sim, OnConfigurationMutated);
            simVm.RefreshLinkedAppsCount();
            Simulators.Add(simVm);
        }

        CompanionApps.Clear();
        foreach (CompanionApp app in config.CompanionApps)
        {
            CompanionApps.Add(new CompanionAppItemViewModel(app, OnAppToggledForSelectedSimulator, OnConfigurationMutated));
        }

        _suppressSettingsSync = true;
        try
        {
            SelectedSimulator = Simulators.FirstOrDefault();
            SelectedCloseBehaviorIndex = (int)config.CloseBehavior;
            StartWithWindows = config.StartWithWindows;
            StartWithWindowsMinimized = config.StartWithWindowsMinimized;
            PlaySoundOnAppsLaunched = config.PlaySoundOnAppsLaunched;
        }
        finally
        {
            _suppressSettingsSync = false;
        }

        SyncAppCheckboxesForSelectedSimulator();
        NotifyAppsCollectionChanged();
    }

    private void OnAppToggledForSelectedSimulator(Guid appId, bool isEnabled)
    {
        if (SelectedSimulator is null)
        {
            return;
        }

        List<Guid> enabledIds = SelectedSimulator.Model.EnabledAppIds;
        if (isEnabled && !enabledIds.Contains(appId))
        {
            enabledIds.Add(appId);
        }
        else if (!isEnabled)
        {
            enabledIds.Remove(appId);
        }

        SelectedSimulator.RefreshLinkedAppsCount();
        OnConfigurationMutated();
    }

    private void OnConfigurationMutated()
    {
        _monitorService?.UpdateConfiguration(_configuration);
        PersistConfigurationFireAndForget();
    }

    private void SyncAppCheckboxesForSelectedSimulator()
    {
        HashSet<Guid> enabledIds = SelectedSimulator is null
            ? []
            : [.. SelectedSimulator.Model.EnabledAppIds];

        foreach (CompanionAppItemViewModel appVm in CompanionApps)
        {
            appVm.SetSelectionSilently(enabledIds.Contains(appVm.Id));
        }
    }

    private void RefreshAllSimulatorCounts()
    {
        foreach (SimulatorItemViewModel sim in Simulators)
        {
            sim.RefreshLinkedAppsCount();
        }
    }

    private void NotifyAppsCollectionChanged()
    {
        OnPropertyChanged(nameof(HasCompanionApps));
        OnPropertyChanged(nameof(ShowEmptyAppsState));
    }

    private void PersistConfigurationFireAndForget()
    {
        if (_configStore is null)
        {
            return;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                await _configStore.SaveAsync(_configuration).ConfigureAwait(false);
            }
            catch (IOException)
            {
                // Ignore transient file lock; next mutation will persist.
            }
        });
    }

    private void SubscribeMonitorEvents(SimulatorMonitorService monitor)
    {
        monitor.SimulatorStarted += sim => Dispatcher.UIThread.Post(() =>
        {
            UpdateDetectedSimulator(sim.Id, isRunning: true);
            StatusMessage = $"{sim.DisplayName} detectado — lanzando apps vinculadas...";
        });

        monitor.SimulatorStopped += sim => Dispatcher.UIThread.Post(() =>
        {
            UpdateDetectedSimulator(sim.Id, isRunning: false);
            StatusMessage = sim.CloseAppsOnExit
                ? $"{sim.DisplayName} cerrado — apps detenidas automáticamente."
                : $"{sim.DisplayName} cerrado — apps mantenidas abiertas.";
        });

        monitor.AppLaunched += app => Dispatcher.UIThread.Post(() =>
        {
            StatusMessage = $"Lanzada en segundo plano: {app.Name}";
        });

        monitor.AllAppsLaunched += (sim, count) =>
        {
            if (_configuration.PlaySoundOnAppsLaunched)
            {
                LaunchSoundPlayer.PlaySuccessChime();
            }

            Dispatcher.UIThread.Post(() =>
            {
                StatusMessage = $"{count} app(s) abiertas para {sim.DisplayName}.";
            });
        };

        monitor.AppClosed += app => Dispatcher.UIThread.Post(() =>
        {
            StatusMessage = $"Cerrada: {app.Name}";
        });
    }

    private void UpdateDetectedSimulator(string simId, bool isRunning)
    {
        foreach (SimulatorItemViewModel sim in Simulators)
        {
            sim.IsDetectedRunning = isRunning && sim.Id == simId;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_monitorService is not null)
        {
            await _monitorService.DisposeAsync().ConfigureAwait(false);
        }
    }
}
