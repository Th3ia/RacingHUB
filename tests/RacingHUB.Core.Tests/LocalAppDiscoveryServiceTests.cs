using RacingHUB.Core.Models;
using RacingHUB.Core.Services;

namespace RacingHUB.Core.Tests;

public sealed class LocalAppDiscoveryServiceTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"RacingHUB_Discovery_{Guid.NewGuid():N}");

    [Fact]
    public async Task ScanInstalledAppsAsync_FindsKnownSimRacingAppsInDirectAndShallowPaths()
    {
        // Direct known path for SimHub
        string simHubPath = CreateFakeExe("SimHub", "SimHubWPF.exe");
        // Direct known path for Fanatec
        string fanatecPath = CreateFakeExe(Path.Combine("Fanatec", "Fanatec Wheel"), "FanatecControlPanel.exe");
        // Custom subfolder (depth 2) for Edge Overlays & SimConnect Manager & Trading Paints
        string edgePath = CreateFakeExe(Path.Combine("CustomVendor", "Edge"), "EdgeOverlays.exe");
        string simConnectPath = CreateFakeExe("SimConnectTools", "SimConnectManager.exe");
        string tpPath = CreateFakeExe("Trading Paints", "Trading Paints.exe");

        var discovery = new LocalAppDiscoveryService(customSearchRoots: [_tempRoot]);
        IReadOnlyList<DiscoveredApp> found = await discovery.ScanInstalledAppsAsync();

        Assert.Equal(5, found.Count);
        Assert.Contains(found, a => a.Key == "simhub" && a.ExecutablePath == simHubPath);
        Assert.Contains(found, a => a.Key == "fanatec" && a.ExecutablePath == fanatecPath);
        Assert.Contains(found, a => a.Key == "edge-overlays" && a.ExecutablePath == edgePath);
        Assert.Contains(found, a => a.Key == "simconnect-manager" && a.ExecutablePath == simConnectPath);
        Assert.Contains(found, a => a.Key == "trading-paints" && a.ExecutablePath == tpPath);
    }

    [Fact]
    public async Task ScanInstalledAppsAsync_IgnoresNonExistentFoldersGracefully()
    {
        var discovery = new LocalAppDiscoveryService(
            customSearchRoots: [Path.Combine(_tempRoot, "DoesNotExist")]);

        IReadOnlyList<DiscoveredApp> found = await discovery.ScanInstalledAppsAsync();

        Assert.Empty(found);
    }

    private string CreateFakeExe(string relativeDir, string exeName)
    {
        string fullDir = Path.Combine(_tempRoot, relativeDir);
        Directory.CreateDirectory(fullDir);
        string filePath = Path.Combine(fullDir, exeName);
        File.WriteAllText(filePath, string.Empty);
        return filePath;
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }
}
