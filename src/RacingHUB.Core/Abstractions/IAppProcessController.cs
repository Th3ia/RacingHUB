using RacingHUB.Core.Models;

namespace RacingHUB.Core.Abstractions;

/// <summary>
/// Starts and gracefully stops external companion applications.
/// </summary>
public interface IAppProcessController
{
    /// <summary>
    /// Attempts to start the specified companion app in the background.
    /// </summary>
    bool TryLaunch(CompanionApp app);

    /// <summary>
    /// Attempts to gracefully close all running instances of the given process name.
    /// </summary>
    bool TryClose(string processName);
}
