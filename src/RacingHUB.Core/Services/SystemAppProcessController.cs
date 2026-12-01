using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using RacingHUB.Core.Abstractions;
using RacingHUB.Core.Models;

namespace RacingHUB.Core.Services;

/// <summary>
/// Launches companion apps (with Win32 background window suppression so they do not steal simulator focus)
/// and closes or terminates them cleanly depending on each app's configuration.
/// </summary>
public sealed class SystemAppProcessController : IAppProcessController
{
    private const int GracefulCloseWaitMs = 400;
    private const int SwShowMinNoActive = 7;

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
            if (started is null)
            {
                return false;
            }

            if (app.StartMinimized && OperatingSystem.IsWindows())
            {
                int startedPid = started.Id;
                string processName = app.GetEffectiveProcessName();
                _ = Task.Run(async () =>
                {
                    if (OperatingSystem.IsWindows())
                    {
                        await MinimizeAppWindowsInBackgroundAsync(processName, startedPid).ConfigureAwait(false);
                    }
                });
            }

            return true;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            return false;
        }
    }

    public bool TryClose(string processName, bool forceKill = false)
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

                    bool sentClose = process.CloseMainWindow();
                    if (!forceKill)
                    {
                        if (sentClose)
                        {
                            closedAny = true;
                        }

                        continue;
                    }

                    // Give the app a brief chance to exit cleanly before terminating the process tree.
                    if (sentClose && process.WaitForExit(GracefulCloseWaitMs))
                    {
                        closedAny = true;
                        continue;
                    }

                    if (!process.HasExited)
                    {
                        process.Kill(entireProcessTree: true);
                    }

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

    /// <summary>
    /// Many WPF/Electron sim-racing apps (SimHub, Fanatec, overlays) ignore STARTUPINFO.wShowWindow
    /// and pop their main window to the foreground after loading. This lightweight post-launch pass
    /// minimizes their visible windows without stealing focus (SW_SHOWMINNOACTIVE) for up to 6 seconds.
    /// </summary>
    [SupportedOSPlatform("windows")]
    private static async Task MinimizeAppWindowsInBackgroundAsync(string processName, int initialPid)
    {
        var targetPids = new HashSet<int> { initialPid };
        int minimizedCount = 0;

        for (int attempt = 0; attempt < 24; attempt++)
        {
            await Task.Delay(250).ConfigureAwait(false);

            CollectMatchingPids(processName, targetPids);
            int minimizedThisPass = MinimizeVisibleWindowsForPids(targetPids);
            if (minimizedThisPass > 0)
            {
                minimizedCount += minimizedThisPass;
                // Keep watching briefly in case a splash screen is replaced by the main window, then stop.
                if (attempt >= 8 && minimizedCount > 0)
                {
                    return;
                }
            }
        }
    }

    private static void CollectMatchingPids(string processName, HashSet<int> targetPids)
    {
        if (string.IsNullOrWhiteSpace(processName))
        {
            return;
        }

        Process[] matches = Process.GetProcessesByName(processName);
        foreach (Process p in matches)
        {
            using (p)
            {
                try
                {
                    targetPids.Add(p.Id);
                }
                catch (InvalidOperationException)
                {
                    // Ignore exited processes.
                }
            }
        }
    }

    [SupportedOSPlatform("windows")]
    private static int MinimizeVisibleWindowsForPids(HashSet<int> targetPids)
    {
        int minimized = 0;

        NativeMethods.EnumWindows((hWnd, _) =>
        {
            if (!NativeMethods.IsWindowVisible(hWnd) || NativeMethods.IsIconic(hWnd))
            {
                return true;
            }

            NativeMethods.GetWindowThreadProcessId(hWnd, out uint windowPid);
            if (targetPids.Contains((int)windowPid))
            {
                NativeMethods.ShowWindowAsync(hWnd, SwShowMinNoActive);
                minimized++;
            }

            return true;
        }, IntPtr.Zero);

        return minimized;
    }

    private static class NativeMethods
    {
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ShowWindowAsync(IntPtr hWnd, int nCmdShow);
    }
}
