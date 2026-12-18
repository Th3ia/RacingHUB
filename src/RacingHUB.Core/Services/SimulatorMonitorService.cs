using RacingHUB.Core.Abstractions;
using RacingHUB.Core.Models;

namespace RacingHUB.Core.Services;

/// <summary>
/// Lightweight background monitor that detects when a configured simulator starts or exits,
/// launches its linked companion apps in the background, and closes only the apps it launched.
/// </summary>
public sealed class SimulatorMonitorService : IAsyncDisposable
{
    private readonly IProcessInspector _processInspector;
    private readonly IAppProcessController _appController;
    private readonly HashSet<string> _runningProcessBuffer = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<Guid> _launchedAppIds = [];
    private readonly object _sync = new();

    private HubConfiguration _configuration;
    private CancellationTokenSource? _cts;
    private Task? _monitorLoopTask;

    public SimulatorMonitorService(
        IProcessInspector processInspector,
        IAppProcessController appController,
        HubConfiguration configuration)
    {
        _processInspector = processInspector ?? throw new ArgumentNullException(nameof(processInspector));
        _appController = appController ?? throw new ArgumentNullException(nameof(appController));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    public SimulatorProfile? ActiveSimulator { get; private set; }

    public bool IsRunning => _monitorLoopTask is { IsCompleted: false };

    public event Action<SimulatorProfile>? SimulatorStarted;
    public event Action<SimulatorProfile>? SimulatorStopped;
    public event Action<CompanionApp>? AppLaunched;
    public event Action<CompanionApp>? AppClosed;
    public event Action<SimulatorProfile, int>? AllAppsLaunched;

    public void UpdateConfiguration(HubConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        lock (_sync)
        {
            _configuration = configuration;
        }
    }

    public void Start()
    {
        if (IsRunning)
        {
            return;
        }

        _cts = new CancellationTokenSource();
        _monitorLoopTask = RunLoopAsync(_cts.Token);
    }

    public async Task StopAsync()
    {
        if (_cts is null)
        {
            return;
        }

        await _cts.CancelAsync().ConfigureAwait(false);

        if (_monitorLoopTask is not null)
        {
            try
            {
                await _monitorLoopTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Expected on shutdown.
            }
        }

        _cts.Dispose();
        _cts = null;
        _monitorLoopTask = null;
    }

    /// <summary>
    /// Executes a single detection cycle. Exposed publicly for deterministic unit testing.
    /// </summary>
    public void EvaluateOnce()
    {
        HubConfiguration config;
        lock (_sync)
        {
            config = _configuration;
        }

        _processInspector.PopulateRunningProcessNames(_runningProcessBuffer);

        if (ActiveSimulator is null)
        {
            TryDetectSimulatorStart(config);
            return;
        }

        if (!IsSimulatorRunning(ActiveSimulator))
        {
            HandleSimulatorExit(config, ActiveSimulator);
        }
    }

    private async Task RunLoopAsync(CancellationToken cancellationToken)
    {
        int intervalMs = _configuration.GetSafePollingIntervalMs();
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(intervalMs));

        EvaluateOnce();

        while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
        {
            EvaluateOnce();
        }
    }

    private void TryDetectSimulatorStart(HubConfiguration config)
    {
        foreach (SimulatorProfile simulator in config.Simulators)
        {
            if (!simulator.IsEnabled || !IsSimulatorRunning(simulator))
            {
                continue;
            }

            ActiveSimulator = simulator;
            SimulatorStarted?.Invoke(simulator);
            LaunchLinkedApps(config, simulator);
            return;
        }
    }

    private int LaunchLinkedApps(HubConfiguration config, SimulatorProfile simulator)
    {
        int launchedCount = 0;

        foreach (Guid appId in simulator.EnabledAppIds)
        {
            CompanionApp? app = FindAppById(config, appId);
            if (app is null)
            {
                continue;
            }

            string processName = app.GetEffectiveProcessName();
            if (!string.IsNullOrEmpty(processName) && _runningProcessBuffer.Contains(processName))
            {
                // Already running before RacingHUB needed it; do not relaunch or force-close later.
                continue;
            }

            if (_appController.TryLaunch(app))
            {
                _launchedAppIds.Add(app.Id);
                launchedCount++;
                AppLaunched?.Invoke(app);
            }
        }

        if (launchedCount > 0)
        {
            AllAppsLaunched?.Invoke(simulator, launchedCount);
        }

        return launchedCount;
    }

    /// <summary>
    /// Manually launches all companion apps linked to <paramref name="profile"/> that are not already running.
    /// Returns the number of apps newly launched.
    /// </summary>
    public int LaunchProfileAppsManually(SimulatorProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        HubConfiguration config;
        lock (_sync)
        {
            config = _configuration;
        }

        _processInspector.PopulateRunningProcessNames(_runningProcessBuffer);
        return LaunchLinkedApps(config, profile);
    }

    /// <summary>
    /// Manually closes all running companion apps linked to <paramref name="profile"/>
    /// (plus any tracked launched apps). Returns the number of apps closed.
    /// </summary>
    public int StopProfileAppsManually(SimulatorProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        HubConfiguration config;
        lock (_sync)
        {
            config = _configuration;
        }

        int closedCount = 0;
        var closedIds = new HashSet<Guid>();

        foreach (Guid appId in profile.EnabledAppIds)
        {
            CompanionApp? app = FindAppById(config, appId);
            if (app is null)
            {
                continue;
            }

            if (_appController.TryClose(app.GetEffectiveProcessName(), app.ForceKillOnClose))
            {
                closedCount++;
                closedIds.Add(app.Id);
                AppClosed?.Invoke(app);
            }

            _launchedAppIds.Remove(app.Id);
        }

        // Also close any remaining tracked apps from previous sessions
        foreach (Guid appId in _launchedAppIds.ToArray())
        {
            if (closedIds.Contains(appId))
            {
                continue;
            }

            CompanionApp? app = FindAppById(config, appId);
            if (app is not null && _appController.TryClose(app.GetEffectiveProcessName(), app.ForceKillOnClose))
            {
                closedCount++;
                AppClosed?.Invoke(app);
            }

            _launchedAppIds.Remove(appId);
        }

        return closedCount;
    }

    /// <summary>
    /// Manually closes all companion apps currently tracked as launched by RacingHUB.
    /// Useful after finishing a multi-session simulator like iRacing where auto-close is disabled.
    /// </summary>
    public void CloseAllLaunchedApps()
    {
        HubConfiguration config;
        lock (_sync)
        {
            config = _configuration;
        }

        CloseTrackedApps(config);
    }

    private void HandleSimulatorExit(HubConfiguration config, SimulatorProfile exitedSimulator)
    {
        if (exitedSimulator.CloseAppsOnExit)
        {
            CloseTrackedApps(config);
        }

        ActiveSimulator = null;
        SimulatorStopped?.Invoke(exitedSimulator);
    }

    private void CloseTrackedApps(HubConfiguration config)
    {
        foreach (Guid appId in _launchedAppIds)
        {
            CompanionApp? app = FindAppById(config, appId);
            if (app is null)
            {
                continue;
            }

            string processName = app.GetEffectiveProcessName();
            if (_appController.TryClose(processName, app.ForceKillOnClose))
            {
                AppClosed?.Invoke(app);
            }
        }

        _launchedAppIds.Clear();
    }

    private bool IsSimulatorRunning(SimulatorProfile simulator)
    {
        foreach (string processName in simulator.ProcessNames)
        {
            if (_runningProcessBuffer.Contains(processName))
            {
                return true;
            }
        }

        return false;
    }

    private static CompanionApp? FindAppById(HubConfiguration config, Guid id)
    {
        foreach (CompanionApp app in config.CompanionApps)
        {
            if (app.Id == id)
            {
                return app;
            }
        }

        return null;
    }

    public ValueTask DisposeAsync() => new(StopAsync());
}
