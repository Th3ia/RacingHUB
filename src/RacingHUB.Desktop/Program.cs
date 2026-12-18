using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Avalonia;
using RacingHUB.Desktop.Services;

namespace RacingHUB.Desktop;

sealed class Program
{
    private const string WindowsAppUserModelId = "Th3ia.RacingHUB";
    private const int ShcneUpdateItem = 0x00002000;
    private const uint ShcnfPathW = 0x0005;
    private const uint ShcnfFlushNoWait = 0x2000;

    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        using var singleInstance = SingleInstanceGuard.TryAcquire();
        if (!singleInstance.IsPrimaryInstance)
        {
            SingleInstanceGuard.NotifyAlreadyRunning();
            return;
        }

        if (OperatingSystem.IsWindows())
        {
            ConfigureWindowsTaskbarIdentity();
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();

    [SupportedOSPlatform("windows")]
    private static void ConfigureWindowsTaskbarIdentity()
    {
        try
        {
            _ = SetCurrentProcessExplicitAppUserModelID(WindowsAppUserModelId);

            string? processPath = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(processPath))
            {
                SHChangeNotify(ShcneUpdateItem, ShcnfPathW | ShcnfFlushNoWait, processPath, IntPtr.Zero);
            }
        }
        catch
        {
            // Non-critical shell notification; never block startup.
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern void SHChangeNotify(int wEventId, uint uFlags, string dwItem1, IntPtr dwItem2);
}
