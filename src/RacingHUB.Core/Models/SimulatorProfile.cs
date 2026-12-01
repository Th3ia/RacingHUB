namespace RacingHUB.Core.Models;

/// <summary>
/// Represents a racing simulator and the subset of companion apps enabled for it.
/// </summary>
public sealed class SimulatorProfile
{
    public required string Id { get; init; }

    public required string DisplayName { get; init; }

    /// <summary>
    /// Process names (without ".exe") that identify this simulator as running.
    /// </summary>
    public List<string> ProcessNames { get; init; } = [];

    /// <summary>
    /// IDs of <see cref="CompanionApp"/> entries to launch automatically for this simulator.
    /// </summary>
    public List<Guid> EnabledAppIds { get; init; } = [];

    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// When true, RacingHUB automatically closes the companion apps it launched once this simulator exits.
    /// Useful to disable for simulators like iRacing where the 3D session closes and reopens frequently.
    /// </summary>
    public bool CloseAppsOnExit { get; set; } = true;
}
