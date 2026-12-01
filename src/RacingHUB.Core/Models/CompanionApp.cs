namespace RacingHUB.Core.Models;

/// <summary>
/// Represents an external companion application (e.g., SimHub, Fanatec Control Panel, overlays)
/// that RacingHUB can launch in the background and optionally terminate when a simulator exits.
/// </summary>
public sealed record CompanionApp
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required string Name { get; init; }

    public required string ExecutablePath { get; init; }

    public string? Arguments { get; init; }

    /// <summary>
    /// Process name without the ".exe" extension used to detect if the app is already running
    /// and to close/terminate it when requested.
    /// </summary>
    public string ProcessName { get; init; } = string.Empty;

    /// <summary>
    /// When true, launches minimized / suppressed into the background without stealing focus from the simulator.
    /// When false, launches normally in the foreground.
    /// </summary>
    public bool StartMinimized { get; set; } = true;

    /// <summary>
    /// When true, ensures the process tree is terminated if a normal close leaves it minimized in the taskbar/tray.
    /// When false, only requests a normal window close (WM_CLOSE).
    /// </summary>
    public bool ForceKillOnClose { get; set; } = true;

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
