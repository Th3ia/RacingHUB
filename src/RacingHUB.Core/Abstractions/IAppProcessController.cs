using RacingHUB.Core.Models;

namespace RacingHUB.Core.Abstractions;

/// <summary>
/// Starts and stops external companion applications.
/// </summary>
public interface IAppProcessController
{
    /// <summary>
    /// Attempts to start the specified companion app (minimized/background or foreground depending on settings).
    /// </summary>
    bool TryLaunch(CompanionApp app);

    /// <summary>
    /// Attempts to close all running instances of the given process name.
    /// When <paramref name="forceKill"/> is true, terminates the process tree if a normal close leaves it running in tray.
    /// </summary>
    bool TryClose(string processName, bool forceKill = false);
}
