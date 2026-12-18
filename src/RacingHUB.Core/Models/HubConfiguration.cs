namespace RacingHUB.Core.Models;

/// <summary>
/// Controls what happens when the user clicks the main window's close (X) button.
/// </summary>
public enum AppCloseBehavior
{
    Ask = 0,
    MinimizeToTray = 1,
    ExitApplication = 2
}

/// <summary>
/// Root persistent configuration for RacingHUB.
/// </summary>
public sealed class HubConfiguration
{
    public const int DefaultPollingIntervalMs = 2000;
    public const int MinimumPollingIntervalMs = 500;

    public List<CompanionApp> CompanionApps { get; init; } = [];

    public List<SimulatorProfile> Simulators { get; init; } = [];

    /// <summary>
    /// Indicates whether the one-time multi-drive initial scan has already completed.
    /// When true, RacingHUB reads from <see cref="CachedDiscoveredApps"/> with zero disk scanning on startup.
    /// </summary>
    public bool HasCompletedInitialAppScan { get; set; }

    /// <summary>
    /// Cached paths of known sim-racing companion apps discovered across local drives.
    /// </summary>
    public List<DiscoveredApp> CachedDiscoveredApps { get; init; } = [];

    /// <summary>
    /// Behavior when the user clicks the close (X) button on RacingHUB's main window.
    /// </summary>
    public AppCloseBehavior CloseBehavior { get; set; } = AppCloseBehavior.Ask;

    /// <summary>
    /// When true, RacingHUB registers itself in Windows HKCU Run to start automatically with Windows.
    /// </summary>
    public bool StartWithWindows { get; set; }

    /// <summary>
    /// When true and <see cref="StartWithWindows"/> is enabled, RacingHUB starts hidden in the system tray (--minimized).
    /// </summary>
    public bool StartWithWindowsMinimized { get; set; } = true;

    /// <summary>
    /// When true, plays a brief chime after all linked companion apps for a simulator have been launched.
    /// </summary>
    public bool PlaySoundOnAppsLaunched { get; set; } = true;

    /// <summary>
    /// Background check interval in milliseconds. Higher values minimize CPU usage.
    /// </summary>
    public int PollingIntervalMs { get; set; } = DefaultPollingIntervalMs;

    public int GetSafePollingIntervalMs() =>
        Math.Max(MinimumPollingIntervalMs, PollingIntervalMs);
}
