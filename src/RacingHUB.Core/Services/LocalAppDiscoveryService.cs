using RacingHUB.Core.Abstractions;
using RacingHUB.Core.Catalog;
using RacingHUB.Core.Models;

namespace RacingHUB.Core.Services;

/// <summary>
/// Multi-drive recursive scanner that locates known sim-racing companion apps across all ready fixed drives
/// (C:\, D:\, E:\, etc.) while aggressively pruning OS/system/game-asset folders to stay fast and safe.
/// Intended to run once on first launch (with results cached in config.json) or on manual user request.
/// </summary>
public sealed class LocalAppDiscoveryService : IAppDiscoveryService
{
    private const int MaxSearchDepth = 5;

    private static readonly EnumerationOptions SafeEnumOptions = new()
    {
        IgnoreInaccessible = true,
        ReturnSpecialDirectories = false,
        AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.System
    };

    private static readonly HashSet<string> SkippedDirectoryNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Windows",
        "$Recycle.Bin",
        "System Volume Information",
        "PerfLogs",
        "Recovery",
        "MSOCache",
        "Config.Msi",
        "WinSxS",
        "Temp",
        "Cache",
        "Caches",
        "node_modules",
        ".git",
        ".vs",
        "obj",
        "steamapps",
        "WindowsApps",
        "Packages",
        "Microsoft",
        "Google",
        "Mozilla",
        "NVIDIA",
        "AMD",
        "Intel"
    };

    private readonly IReadOnlyList<string> _searchRoots;
    private readonly IReadOnlyList<KnownAppSignature> _catalog;

    public LocalAppDiscoveryService(
        IReadOnlyList<string>? customSearchRoots = null,
        IReadOnlyList<KnownAppSignature>? customCatalog = null)
    {
        _searchRoots = customSearchRoots ?? BuildDefaultMultiDriveSearchRoots();
        _catalog = customCatalog ?? KnownSimRacingApps.All;
    }

    public Task<IReadOnlyList<DiscoveredApp>> ScanInstalledAppsAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run(() => ScanSynchronously(cancellationToken), cancellationToken);
    }

    private IReadOnlyList<DiscoveredApp> ScanSynchronously(CancellationToken cancellationToken)
    {
        var found = new Dictionary<string, DiscoveredApp>(StringComparer.OrdinalIgnoreCase);

        // Pass 1: Instant O(1) probe of known relative paths across all roots/drives.
        foreach (KnownAppSignature sig in _catalog)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string? directMatch = TryFindByDirectPaths(sig);
            if (directMatch is not null)
            {
                found[sig.Key] = ToDiscoveredApp(sig, directMatch);
            }
        }

        // Pass 2: Pruned recursive scan across all fixed drives only for apps not yet found.
        List<KnownAppSignature> remaining = _catalog.Where(s => !found.ContainsKey(s.Key)).ToList();
        if (remaining.Count == 0)
        {
            return found.Values.ToList();
        }

        var exeLookup = BuildExecutableLookup(remaining);
        foreach (string root in _searchRoots)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!Directory.Exists(root))
            {
                continue;
            }

            ScanDirectoryRecursive(root, currentDepth: 0, exeLookup, found, cancellationToken);
            if (found.Count == _catalog.Count)
            {
                break;
            }
        }

        return found.Values.ToList();
    }

    private string? TryFindByDirectPaths(KnownAppSignature sig)
    {
        foreach (string root in _searchRoots)
        {
            if (!Directory.Exists(root))
            {
                continue;
            }

            foreach (string relativePath in sig.KnownRelativePaths)
            {
                string normalized = relativePath.Replace('\\', Path.DirectorySeparatorChar);
                string candidate = Path.Combine(root, normalized);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    private void ScanDirectoryRecursive(
        string directory,
        int currentDepth,
        Dictionary<string, KnownAppSignature> exeLookup,
        Dictionary<string, DiscoveredApp> found,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (found.Count == _catalog.Count)
        {
            return;
        }

        try
        {
            foreach (string file in Directory.EnumerateFiles(directory, "*.exe", SafeEnumOptions))
            {
                string fileName = Path.GetFileName(file);
                if (exeLookup.TryGetValue(fileName, out KnownAppSignature? sig) && !found.ContainsKey(sig.Key))
                {
                    found[sig.Key] = ToDiscoveredApp(sig, file);
                    if (found.Count == _catalog.Count)
                    {
                        return;
                    }
                }
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return;
        }

        if (currentDepth >= MaxSearchDepth)
        {
            return;
        }

        try
        {
            foreach (string subDir in Directory.EnumerateDirectories(directory, "*", SafeEnumOptions))
            {
                string dirName = Path.GetFileName(subDir);
                if (SkippedDirectoryNames.Contains(dirName))
                {
                    continue;
                }

                ScanDirectoryRecursive(subDir, currentDepth + 1, exeLookup, found, cancellationToken);
                if (found.Count == _catalog.Count)
                {
                    return;
                }
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            // Ignore protected or unmounted folders safely.
        }
    }

    private static Dictionary<string, KnownAppSignature> BuildExecutableLookup(IEnumerable<KnownAppSignature> signatures)
    {
        var map = new Dictionary<string, KnownAppSignature>(StringComparer.OrdinalIgnoreCase);
        foreach (KnownAppSignature sig in signatures)
        {
            foreach (string exeName in sig.ExecutableNames)
            {
                map.TryAdd(exeName, sig);
            }
        }

        return map;
    }

    private static DiscoveredApp ToDiscoveredApp(KnownAppSignature sig, string fullPath) => new()
    {
        Key = sig.Key,
        DisplayName = sig.DisplayName,
        ExecutablePath = fullPath,
        Category = sig.Category,
        Monogram = sig.Monogram,
        AccentColor = sig.AccentColor
    };

    private static IReadOnlyList<string> BuildDefaultMultiDriveSearchRoots()
    {
        var orderedRoots = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void AddRoot(string? path)
        {
            if (!string.IsNullOrWhiteSpace(path) && seen.Add(path))
            {
                orderedRoots.Add(path);
            }
        }

        // Priority 1: Common Windows app install locations (fastest hits).
        AddRoot(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));
        AddRoot(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86));

        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!string.IsNullOrWhiteSpace(localAppData))
        {
            AddRoot(Path.Combine(localAppData, "Programs"));
            AddRoot(localAppData);
        }

        // Priority 2: All ready fixed local drives (C:\, D:\, E:\, etc.) for custom installs on secondary disks.
        try
        {
            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                if (drive.DriveType == DriveType.Fixed && drive.IsReady)
                {
                    AddRoot(drive.RootDirectory.FullName);
                }
            }
        }
        catch (IOException)
        {
            // Fall back to already collected standard roots.
        }

        return orderedRoots;
    }
}
