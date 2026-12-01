namespace RacingHUB.Core.Models;

/// <summary>
/// Represents an external companion application (e.g., SimHub, Fanatec Control Panel, overlays)
/// that RacingHUB can launch in the background and optionally close when a simulator exits.
/// </summary>
public sealed record CompanionApp
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required string Name { get; init; }

    public required string ExecutablePath { get; init; }

    public string? Arguments { get; init; }

    /// <summary>
    /// Process name without the ".exe" extension used to detect if the app is already running
    /// and to close it cleanly when the simulator exits.
    /// </summary>
    public string ProcessName { get; init; } = string.Empty;

    public bool StartMinimized { get; init; } = true;

    /// <summary>
    /// Returns the effective process name, falling back to the executable filename without extension.
    /// </summary>
    public string GetEffectiveProcessName()
    {
        if (!string.IsNullOrWhiteSpace(ProcessName))
        {
            return ProcessName.Trim();
        }

        if (string.IsNullOrWhiteSpace(ExecutablePath))
        {
            return string.Empty;
        }

        int lastSeparator = ExecutablePath.LastIndexOfAny(['\\', '/']);
        string fileName = lastSeparator >= 0
            ? ExecutablePath[(lastSeparator + 1)..]
            : ExecutablePath;

        return Path.GetFileNameWithoutExtension(fileName);
    }
}
