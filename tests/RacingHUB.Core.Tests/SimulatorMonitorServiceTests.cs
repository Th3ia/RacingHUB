using RacingHUB.Core.Abstractions;
using RacingHUB.Core.Catalog;
using RacingHUB.Core.Models;
using RacingHUB.Core.Services;

namespace RacingHUB.Core.Tests;

public sealed class SimulatorMonitorServiceTests
{
    private sealed class FakeProcessInspector : IProcessInspector
    {
        public HashSet<string> RunningProcesses { get; } = new(StringComparer.OrdinalIgnoreCase);

        public void PopulateRunningProcessNames(HashSet<string> buffer)
        {
            buffer.Clear();
            foreach (string name in RunningProcesses)
            {
                buffer.Add(name);
            }
        }
    }

    private sealed class FakeAppProcessController : IAppProcessController
    {
        public List<string> LaunchedAppNames { get; } = [];
        public List<string> ClosedProcessNames { get; } = [];
        public List<(string ProcessName, bool ForceKill)> CloseCalls { get; } = [];

        public bool TryLaunch(CompanionApp app)
        {
            LaunchedAppNames.Add(app.Name);
            return true;
        }

        public bool TryClose(string processName, bool forceKill = false)
        {
            ClosedProcessNames.Add(processName);
            CloseCalls.Add((processName, forceKill));
            return true;
        }
    }

    private static (HubConfiguration Config, CompanionApp Fanatec, CompanionApp SimHub, CompanionApp Overlay) CreateSimRacingSetup()
    {
        var fanatec = new CompanionApp { Name = "Fanatec Control Panel", ExecutablePath = @"C:\Fanatec\FanatecControlPanel.exe" };
        var simHub = new CompanionApp { Name = "SimHub", ExecutablePath = @"C:\SimHub\SimHubWPF.exe" };
        var overlay = new CompanionApp { Name = "iRacing Overlay", ExecutablePath = @"C:\Overlay\iOverlay.exe" };

        HubConfiguration config = DefaultSimulators.CreateInitialConfiguration();
        config.CompanionApps.AddRange([fanatec, simHub, overlay]);

        // iRacing uses Fanatec + SimHub + Overlay
        config.Simulators.Single(s => s.Id == "iracing").EnabledAppIds.AddRange([fanatec.Id, simHub.Id, overlay.Id]);

        // F1 25 and ACC only use Fanatec + SimHub
        config.Simulators.Single(s => s.Id == "f1-25").EnabledAppIds.AddRange([fanatec.Id, simHub.Id]);
        config.Simulators.Single(s => s.Id == "acc").EnabledAppIds.AddRange([fanatec.Id, simHub.Id]);

        return (config, fanatec, simHub, overlay);
    }

    [Fact]
    public void IRacing_KeepsAppsOpenBetweenSessions_AndClosesThemOnManualRequest()
    {
        var (config, _, _, _) = CreateSimRacingSetup();
        var inspector = new FakeProcessInspector();
        var controller = new FakeAppProcessController();
        var monitor = new SimulatorMonitorService(inspector, controller, config);

        // Sim not running yet
        monitor.EvaluateOnce();
        Assert.Null(monitor.ActiveSimulator);
        Assert.Empty(controller.LaunchedAppNames);

        // User joins first iRacing session
        inspector.RunningProcesses.Add("iRacingSim64DX11");
        monitor.EvaluateOnce();

        Assert.Equal("iracing", monitor.ActiveSimulator?.Id);
        Assert.Equal(["Fanatec Control Panel", "SimHub", "iRacing Overlay"], controller.LaunchedAppNames);

        // User leaves session back to iRacing UI -> apps must STAY OPEN (CloseAppsOnExit = false)
        inspector.RunningProcesses.Remove("iRacingSim64DX11");
        monitor.EvaluateOnce();

        Assert.Null(monitor.ActiveSimulator);
        Assert.Empty(controller.ClosedProcessNames);

        // When user is done racing for the day, 1-click manual close closes all launched apps
        monitor.CloseAllLaunchedApps();
        Assert.Equal(["FanatecControlPanel", "SimHubWPF", "iOverlay"], controller.ClosedProcessNames);
    }

    [Theory]
    [InlineData("F1_25", "f1-25")]
    [InlineData("AC2-Win64-Shipping", "acc")]
    public void F1AndAcc_LaunchOnlyFanatecAndSimHub_AndAutoCloseOnExit(string simProcess, string expectedSimId)
    {
        var (config, _, _, _) = CreateSimRacingSetup();
        var inspector = new FakeProcessInspector();
        var controller = new FakeAppProcessController();
        var monitor = new SimulatorMonitorService(inspector, controller, config);

        inspector.RunningProcesses.Add(simProcess);
        monitor.EvaluateOnce();

        Assert.Equal(expectedSimId, monitor.ActiveSimulator?.Id);
        Assert.Equal(["Fanatec Control Panel", "SimHub"], controller.LaunchedAppNames);
        Assert.DoesNotContain("iRacing Overlay", controller.LaunchedAppNames);

        // Continuous session ends -> CloseAppsOnExit = true automatically closes them
        inspector.RunningProcesses.Remove(simProcess);
        monitor.EvaluateOnce();

        Assert.Null(monitor.ActiveSimulator);
        Assert.Equal(["FanatecControlPanel", "SimHubWPF"], controller.ClosedProcessNames);
    }

    [Fact]
    public void AlreadyRunningCompanionApp_IsNotRelaunchedOrClosedOnSimulatorExit()
    {
        var (config, _, _, _) = CreateSimRacingSetup();
        var inspector = new FakeProcessInspector();
        var controller = new FakeAppProcessController();
        var monitor = new SimulatorMonitorService(inspector, controller, config);

        // SimHub was already open manually before starting F1 25
        inspector.RunningProcesses.Add("SimHubWPF");
        inspector.RunningProcesses.Add("F1_25");
        monitor.EvaluateOnce();

        Assert.Equal(["Fanatec Control Panel"], controller.LaunchedAppNames);

        // F1 25 closes: only Fanatec (launched by RacingHUB) should be closed
        inspector.RunningProcesses.Remove("F1_25");
        monitor.EvaluateOnce();

        Assert.Equal(["FanatecControlPanel"], controller.ClosedProcessNames);
    }

    [Fact]
    public void ManualLaunchAndStop_StartsAndStopsProfileAppsEvenWithoutSimRunning()
    {
        var (config, _, _, _) = CreateSimRacingSetup();
        var inspector = new FakeProcessInspector();
        var controller = new FakeAppProcessController();
        var monitor = new SimulatorMonitorService(inspector, controller, config);
        SimulatorProfile iracing = config.Simulators.Single(s => s.Id == "iracing");

        int launched = monitor.LaunchProfileAppsManually(iracing);

        Assert.Equal(3, launched);
        Assert.Equal(["Fanatec Control Panel", "SimHub", "iRacing Overlay"], controller.LaunchedAppNames);

        int stopped = monitor.StopProfileAppsManually(iracing);

        Assert.Equal(3, stopped);
        Assert.Equal(["FanatecControlPanel", "SimHubWPF", "iOverlay"], controller.ClosedProcessNames);
    }

    [Fact]
    public void PerAppForceKillSetting_IsPassedToAppProcessController()
    {
        var (config, fanatec, simHub, _) = CreateSimRacingSetup();
        fanatec.ForceKillOnClose = true;
        simHub.ForceKillOnClose = false;

        var inspector = new FakeProcessInspector();
        var controller = new FakeAppProcessController();
        var monitor = new SimulatorMonitorService(inspector, controller, config);
        SimulatorProfile f1 = config.Simulators.Single(s => s.Id == "f1-25");

        monitor.StopProfileAppsManually(f1);

        Assert.Contains(("FanatecControlPanel", true), controller.CloseCalls);
        Assert.Contains(("SimHubWPF", false), controller.CloseCalls);
    }

    [Fact]
    public void AllAppsLaunched_FiresOncePerBatch_AndDoesNotFireWhenNothingLaunched()
    {
        var (config, _, _, _) = CreateSimRacingSetup();
        var inspector = new FakeProcessInspector();
        var controller = new FakeAppProcessController();
        var monitor = new SimulatorMonitorService(inspector, controller, config);

        var batches = new List<(string SimId, int Count)>();
        monitor.AllAppsLaunched += (sim, count) => batches.Add((sim.Id, count));

        // 1. Auto-detect F1 25 with 2 apps -> fires once with count 2
        inspector.RunningProcesses.Add("F1_25");
        monitor.EvaluateOnce();
        Assert.Single(batches);
        Assert.Equal(("f1-25", 2), batches[0]);

        // 2. Manual launch when all apps are already running -> does NOT fire again
        SimulatorProfile f1 = config.Simulators.Single(s => s.Id == "f1-25");
        inspector.RunningProcesses.Add("FanatecControlPanel");
        inspector.RunningProcesses.Add("SimHubWPF");
        int launched = monitor.LaunchProfileAppsManually(f1);
        Assert.Equal(0, launched);
        Assert.Single(batches);
    }
}
