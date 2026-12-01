using RacingHUB.Core.Models;
using RacingHUB.Core.Services;

namespace RacingHUB.Core.Tests;

public sealed class LocalAppDiscoveryServiceTests : IDisposable
{
    private readonly string _tempDriveC = Path.Combine(Path.GetTempPath(), $"RacingHUB_DriveC_{Guid.NewGuid():N}");
    private readonly string _tempDriveD = Path.Combine(Path.GetTempPath(), $"RacingHUB_DriveD_{Guid.NewGuid():N}");

    [Fact]
    public async Task ScanInstalledAppsAsync_FindsKnownSimRacingAppsAcrossMultipleDrivesAndDeepFolders()
    {
        // Drive C: direct known paths
        string simHubPath = CreateFakeExe(_tempDriveC, "SimHub", "SimHubWPF.exe");
        string fanatecPath = CreateFakeExe(_tempDriveC, Path.Combine("Fanatec", "Fanatec Wheel"), "FanatecControlPanel.exe");

        // Drive D: nested custom folders (depth 3-4)
        string edgePath = CreateFakeExe(_tempDriveD, Path.Combine("SimRacing", "Tools", "Edge"), "EdgeOverlays.exe");
        string simConnectPath = CreateFakeExe(_tempDriveD, Path.Combine("Juegos", "Utilidades", "SimConnect"), "SimConnectManager.exe");
        string tpPath = CreateFakeExe(_tempDriveD, Path.Combine("SimRacing", "Trading Paints"), "Trading Paints.exe");

        var discovery = new LocalAppDiscoveryService(customSearchRoots: [_tempDriveC, _tempDriveD]);
        IReadOnlyList<DiscoveredApp> found = await discovery.ScanInstalledAppsAsync();

        Assert.Equal(5, found.Count);
        Assert.Contains(found, a => a.Key == "simhub" && a.ExecutablePath == simHubPath);
        Assert.Contains(found, a => a.Key == "fanatec" && a.ExecutablePath == fanatecPath);
        Assert.Contains(found, a => a.Key == "edge-overlays" && a.ExecutablePath == edgePath);
        Assert.Contains(found, a => a.Key == "simconnect-manager" && a.ExecutablePath == simConnectPath);
        Assert.Contains(found, a => a.Key == "trading-paints" && a.ExecutablePath == tpPath);
    }

    [Fact]
    public async Task ScanInstalledAppsAsync_SkipsPrunedSystemFoldersLikeWindowsAndNodeModules()
    {
        CreateFakeExe(_tempDriveC, Path.Combine("Windows", "System32"), "SimHubWPF.exe");
        CreateFakeExe(_tempDriveC, Path.Combine("Project", "node_modules", "pkg"), "EdgeOverlays.exe");

        var discovery = new LocalAppDiscoveryService(customSearchRoots: [_tempDriveC]);
        IReadOnlyList<DiscoveredApp> found = await discovery.ScanInstalledAppsAsync();

        Assert.Empty(found);
    }

    [Fact]
    public async Task ScanInstalledAppsAsync_IgnoresNonExistentFoldersGracefully()
    {
        var discovery = new LocalAppDiscoveryService(
            customSearchRoots: [Path.Combine(_tempDriveC, "DoesNotExist")]);

        IReadOnlyList<DiscoveredApp> found = await discovery.ScanInstalledAppsAsync();

        Assert.Empty(found);
    }

    private static string CreateFakeExe(string root, string relativeDir, string exeName)
    {
        string fullDir = Path.Combine(root, relativeDir);
        Directory.CreateDirectory(fullDir);
        string filePath = Path.Combine(fullDir, exeName);
        File.WriteAllText(filePath, string.Empty);
        return filePath;
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDriveC))
        {
            Directory.Delete(_tempDriveC, recursive: true);
        }

        if (Directory.Exists(_tempDriveD))
        {
            Directory.Delete(_tempDriveD, recursive: true);
        }
    }
}
