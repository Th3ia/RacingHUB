using RacingHUB.Core.Models;
using RacingHUB.Core.Services;

namespace RacingHUB.Core.Tests;

public sealed class JsonConfigurationStoreTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"RacingHUB_Tests_{Guid.NewGuid():N}");

    [Fact]
    public async Task LoadAsync_CreatesDefaultPresets_WithIRacingF1AndAcc()
    {
        string configPath = Path.Combine(_tempDir, "config.json");
        var store = new JsonConfigurationStore(configPath);

        HubConfiguration config = await store.LoadAsync();

        Assert.True(File.Exists(configPath));
        Assert.Equal(["iracing", "f1-25", "acc"], config.Simulators.Select(s => s.Id).ToArray());
    }

    [Fact]
    public async Task SaveAndLoad_PreservesCompanionAppsAndSimulatorAssignments()
    {
        string configPath = Path.Combine(_tempDir, "config.json");
        var store = new JsonConfigurationStore(configPath);

        HubConfiguration config = await store.LoadAsync();
        var simHub = new CompanionApp { Name = "SimHub", ExecutablePath = @"C:\SimHub\SimHubWPF.exe" };
        config.CompanionApps.Add(simHub);
        config.Simulators.Single(s => s.Id == "iracing").EnabledAppIds.Add(simHub.Id);

        await store.SaveAsync(config);
        HubConfiguration reloaded = await store.LoadAsync();

        Assert.Single(reloaded.CompanionApps);
        Assert.Equal("SimHub", reloaded.CompanionApps[0].Name);
        Assert.Contains(simHub.Id, reloaded.Simulators.Single(s => s.Id == "iracing").EnabledAppIds);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }
}
