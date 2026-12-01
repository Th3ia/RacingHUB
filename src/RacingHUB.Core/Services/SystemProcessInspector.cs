using System.Diagnostics;
using RacingHUB.Core.Abstractions;

namespace RacingHUB.Core.Services;

/// <summary>
/// Cross-platform process inspector backed by <see cref="Process.GetProcesses()"/>.
/// Explicitly disposes every <see cref="Process"/> handle to prevent OS handle leaks during long sessions.
/// </summary>
public sealed class SystemProcessInspector : IProcessInspector
{
    public void PopulateRunningProcessNames(HashSet<string> buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        buffer.Clear();

        Process[] processes = Process.GetProcesses();
        foreach (Process process in processes)
        {
            using (process)
            {
                try
                {
                    if (!string.IsNullOrEmpty(process.ProcessName))
                    {
                        buffer.Add(process.ProcessName);
                    }
                }
                catch (InvalidOperationException)
                {
                    // Process exited while enumerating; safe to ignore.
                }
            }
        }
    }
}
