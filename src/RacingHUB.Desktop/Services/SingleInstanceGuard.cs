using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RacingHUB.Desktop.Services;

/// <summary>
/// Ensures only one instance of RacingHUB runs per user session using a named OS Mutex,
/// and displays a lightweight native message if a second instance is launched.
/// </summary>
public sealed class SingleInstanceGuard : IDisposable
{
    private const string MutexName = @"Local\Th3ia.RacingHUB.SingleInstance";
    private const uint MbOk = 0x00000000;
    private const uint MbIconInformation = 0x00000040;
    private const uint MbSetForeground = 0x00010000;

    private readonly Mutex? _mutex;

    private SingleInstanceGuard(Mutex? mutex, bool isPrimaryInstance)
    {
        _mutex = mutex;
        IsPrimaryInstance = isPrimaryInstance;
    }

    public bool IsPrimaryInstance { get; }

    public static SingleInstanceGuard TryAcquire()
    {
        var mutex = new Mutex(initiallyOwned: true, MutexName, out bool createdNew);
        if (!createdNew)
        {
            mutex.Dispose();
            return new SingleInstanceGuard(null, isPrimaryInstance: false);
        }

        return new SingleInstanceGuard(mutex, isPrimaryInstance: true);
    }

    public static void NotifyAlreadyRunning()
    {
        const string title = "RacingHUB";
        const string message = "RacingHUB ya está iniciado.";

        if (OperatingSystem.IsWindows())
        {
            ShowWindowsMessageBox(title, message);
            return;
        }

        Console.WriteLine(message);
    }

    [SupportedOSPlatform("windows")]
    private static void ShowWindowsMessageBox(string title, string message)
    {
        try
        {
            _ = NativeMethods.MessageBoxW(
                IntPtr.Zero,
                message,
                title,
                MbOk | MbIconInformation | MbSetForeground);
        }
        catch
        {
            // Ignore if UI session cannot display a native dialog.
        }
    }

    public void Dispose()
    {
        if (_mutex is null)
        {
            return;
        }

        try
        {
            if (IsPrimaryInstance)
            {
                _mutex.ReleaseMutex();
            }
        }
        catch (ApplicationException)
        {
            // Mutex may be released from another thread on shutdown; safe to ignore.
        }
        finally
        {
            _mutex.Dispose();
        }
    }

    private static class NativeMethods
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int MessageBoxW(IntPtr hWnd, string lpText, string lpCaption, uint uType);
    }
}
