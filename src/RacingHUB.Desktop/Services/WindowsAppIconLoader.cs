using System.Collections.Concurrent;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.Versioning;
using AvaloniaBitmap = Avalonia.Media.Imaging.Bitmap;

namespace RacingHUB.Desktop.Services;

/// <summary>
/// Extracts and caches real Windows executable icons as Avalonia <see cref="AvaloniaBitmap"/> instances.
/// Safely returns null on non-Windows platforms or if extraction fails so the UI falls back to a monogram badge.
/// </summary>
public static class WindowsAppIconLoader
{
    private static readonly ConcurrentDictionary<string, AvaloniaBitmap?> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static AvaloniaBitmap? TryLoadIcon(string? executablePath)
    {
        if (!OperatingSystem.IsWindows() || string.IsNullOrWhiteSpace(executablePath))
        {
            return null;
        }

        return Cache.GetOrAdd(executablePath, ExtractWindowsIcon);
    }

    [SupportedOSPlatform("windows")]
    private static AvaloniaBitmap? ExtractWindowsIcon(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            using Icon? icon = Icon.ExtractAssociatedIcon(path);
            if (icon is null)
            {
                return null;
            }

            using System.Drawing.Bitmap gdiBitmap = icon.ToBitmap();
            using var ms = new MemoryStream();
            gdiBitmap.Save(ms, ImageFormat.Png);
            ms.Position = 0;

            return new AvaloniaBitmap(ms);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
