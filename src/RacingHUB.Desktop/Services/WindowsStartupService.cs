using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace RacingHUB.Desktop.Services;

/// <summary>
/// Manages registering or removing RacingHUB in Windows per-user startup
/// (HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run) using lightweight Win32 P/Invoke.
/// </summary>
public static class WindowsStartupService
{
    public const string MinimizedArgument = "--minimized";
    private const string RunSubKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "RacingHUB";

    private static readonly IntPtr HkeyCurrentUser = new(unchecked((int)0x80000001));
    private const uint KeyWrite = 0x20006;
    private const uint RegSz = 1;
    private const int ErrorSuccess = 0;
    private const int ErrorFileNotFound = 2;

    public static bool ApplyStartupSetting(bool startWithWindows, bool startMinimized)
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        return startWithWindows
            ? EnableStartup(startMinimized)
            : DisableStartup();
    }

    public static string BuildStartupCommand(string executablePath, bool startMinimized)
    {
        return startMinimized
            ? $"\"{executablePath}\" {MinimizedArgument}"
            : $"\"{executablePath}\"";
    }

    [SupportedOSPlatform("windows")]
    private static bool EnableStartup(bool startMinimized)
    {
        string? processPath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(processPath) ||
            processPath.EndsWith("dotnet.exe", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string command = BuildStartupCommand(processPath, startMinimized);
        int openResult = NativeMethods.RegCreateKeyExW(
            HkeyCurrentUser,
            RunSubKey,
            0,
            null,
            0,
            KeyWrite,
            IntPtr.Zero,
            out IntPtr hKey,
            out _);

        if (openResult != ErrorSuccess || hKey == IntPtr.Zero)
        {
            return false;
        }

        try
        {
            byte[] data = Encoding.Unicode.GetBytes(command + '\0');
            int setResult = NativeMethods.RegSetValueExW(
                hKey,
                ValueName,
                0,
                RegSz,
                data,
                (uint)data.Length);

            return setResult == ErrorSuccess;
        }
        finally
        {
            _ = NativeMethods.RegCloseKey(hKey);
        }
    }

    [SupportedOSPlatform("windows")]
    private static bool DisableStartup()
    {
        int openResult = NativeMethods.RegOpenKeyExW(
            HkeyCurrentUser,
            RunSubKey,
            0,
            KeyWrite,
            out IntPtr hKey);

        if (openResult != ErrorSuccess || hKey == IntPtr.Zero)
        {
            return openResult == ErrorFileNotFound;
        }

        try
        {
            int deleteResult = NativeMethods.RegDeleteValueW(hKey, ValueName);
            return deleteResult is ErrorSuccess or ErrorFileNotFound;
        }
        finally
        {
            _ = NativeMethods.RegCloseKey(hKey);
        }
    }

    private static class NativeMethods
    {
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        public static extern int RegCreateKeyExW(
            IntPtr hKey,
            string lpSubKey,
            uint reserved,
            string? lpClass,
            uint dwOptions,
            uint samDesired,
            IntPtr lpSecurityAttributes,
            out IntPtr phkResult,
            out uint lpdwDisposition);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        public static extern int RegOpenKeyExW(
            IntPtr hKey,
            string lpSubKey,
            uint ulOptions,
            uint samDesired,
            out IntPtr phkResult);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        public static extern int RegSetValueExW(
            IntPtr hKey,
            string lpValueName,
            uint reserved,
            uint dwType,
            byte[] lpData,
            uint cbData);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        public static extern int RegDeleteValueW(IntPtr hKey, string lpValueName);

        [DllImport("advapi32.dll")]
        public static extern int RegCloseKey(IntPtr hKey);
    }
}
