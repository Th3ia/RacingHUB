using System.ComponentModel;
using System.Diagnostics;
using RacingHUB.Core.Abstractions;
using RacingHUB.Core.Models;

namespace RacingHUB.Core.Services;

/// <summary>
/// Launches and gracefully closes companion applications via <see cref="Process"/>.
/// </summary>
public sealed class SystemAppProcessController : IAppProcessController
{
    public bool TryLaunch(CompanionApp app)
    {
        ArgumentNullException.ThrowIfNull(app);

        if (string.IsNullOrWhiteSpace(app.ExecutablePath) || !File.Exists(app.ExecutablePath))
        {
            return false;
        }

        string? workingDirectory = Path.GetDirectoryName(app.ExecutablePath);
        var startInfo = new ProcessStartInfo
        {
            FileName = app.ExecutablePath,
            Arguments = app.Arguments ?? string.Empty,
            WorkingDirectory = string.IsNullOrEmpty(workingDirectory) ? string.Empty : workingDirectory,
            UseShellExecute = true,
            WindowStyle = app.StartMinimized ? ProcessWindowStyle.Minimized : ProcessWindowStyle.Normal
        };

        try
        {
            using Process? started = Process.Start(startInfo);
            return started is not null;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            return false;
        }
    }

    public bool TryClose(string processName)
    {
        if (string.IsNullOrWhiteSpace(processName))
        {
            return false;
        }

        bool closedAny = false;
        Process[] matches = Process.GetProcessesByName(processName);

        foreach (Process process in matches)
        {
            using (process)
            {
                try
                {
                    if (process.HasExited)
                    {
                        continue;
                    }

                    // Ask the window to close gracefully first so apps like SimHub save settings cleanly.
                    if (process.CloseMainWindow())
                    {
                        closedAny = true;
                        continue;
                    }

                    // Fallback for tray/background apps without a standard main window.
                    process.Kill(entireProcessTree: true);
                    closedAny = true;
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
                {
                    // Process may be elevated or already exited.
                }
            }
        }

        return closedAny;
    }
}
