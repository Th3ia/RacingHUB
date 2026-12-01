using RacingHUB.Core.Abstractions;
using RacingHUB.Core.Catalog;
using RacingHUB.Core.Models;

namespace RacingHUB.Core.Services;

/// <summary>
/// Fast, bounded scanner that locates known sim-racing companion apps in standard install folders
/// without crawling the entire filesystem or impacting game performance.
/// </summary>
public sealed class LocalAppDiscoveryService : IAppDiscoveryService
{
    private const int MaxSearchDepth = 2;

    private readonly IReadOnlyList<string> _searchRoots;
    private readonly IReadOnlyList<KnownAppSignature> _catalog;

    public LocalAppDiscoveryService(
        IReadOnlyList<string>? customSearchRoots = null,
        IReadOnlyList<KnownAppSignature>? customCatalog = null)
    {
        _searchRoots = customSearchRoots ?? BuildDefaultWindowsSearchRoots();
        _catalog = customCatalog ?? KnownSimRacingApps.All;
    }

    public Task<IReadOnlyList<DiscoveredApp>> ScanInstalledAppsAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run(() => ScanSynchronously(cancellationToken), cancellationToken);
    }

    private IReadOnlyList<DiscoveredApp> ScanSynchronously(CancellationToken cancellationToken)
    {
        var found = new Dictionary<string, DiscoveredApp>(StringComparer.OrdinalIgnoreCase);

        // Pass 1: Instant O(1) probe of known relative paths under each root.
        foreach (KnownAppSignature sig in _catalog)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string? directMatch = TryFindByDirectPaths(sig);
            if (directMatch is not null)
            {
                found[sig.Key] = ToDiscoveredApp(sig, directMatch);
            }
        }

        // Pass 2: Shallow bounded scan (depth <= 2) only for apps still not found.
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

            ScanDirectoryShallow(root, currentDepth: 0, exeLookup, found, cancellationToken);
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

    private static void ScanDirectoryShallow(
        string directory,
        int currentDepth,
        Dictionary<string, KnownAppSignature> exeLookup,
        Dictionary<string, DiscoveredApp> found,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            foreach (string file in Directory.EnumerateFiles(directory, "*.exe"))
            {
                string fileName = Path.GetFileName(file);
                if (exeLookup.TryGetValue(fileName, out KnownAppSignature? sig) && !found.ContainsKey(sig.Key))
                {
                    found[sig.Key] = ToDiscoveredApp(sig, file);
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
            foreach (string subDir in Directory.EnumerateDirectories(directory))
            {
                ScanDirectoryShallow(subDir, currentDepth + 1, exeLookup, found, cancellationToken);
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            // Ignore protected system folders safely.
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

    private static IReadOnlyList<string> BuildDefaultWindowsSearchRoots()
    {
        var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        AddIfNonEmpty(roots, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));
        AddIfNonEmpty(roots, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86));

        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        AddIfNonEmpty(roots, localAppData);
        if (!string.IsNullOrWhiteSpace(localAppData))
        {
            roots.Add(Path.Combine(localAppData, "Programs"));
        }

        return roots.ToList();
    }

    private static void AddIfNonEmpty(HashSet<string> set, string path)
    {
        if (!string.IsNullOrWhiteSpace(path))
        {
            set.Add(path);
        }
    }
}
