namespace RacingHUB.Core.Models;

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
    /// Background check interval in milliseconds. Higher values minimize CPU usage.
    /// </summary>
    public int PollingIntervalMs { get; set; } = DefaultPollingIntervalMs;

    public int GetSafePollingIntervalMs() =>
        Math.Max(MinimumPollingIntervalMs, PollingIntervalMs);
}
