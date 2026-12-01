using RacingHUB.Core.Models;

namespace RacingHUB.Core.Catalog;

/// <summary>
/// Provides the initial built-in simulator presets for RacingHUB.
/// </summary>
public static class DefaultSimulators
{
    public static HubConfiguration CreateInitialConfiguration() => new()
    {
        PollingIntervalMs = HubConfiguration.DefaultPollingIntervalMs,
        Simulators =
        [
            new SimulatorProfile
            {
                Id = "iracing",
                DisplayName = "iRacing",
                ProcessNames = ["iRacingSim64DX11"],
                CloseAppsOnExit = false
            },
            new SimulatorProfile
            {
                Id = "f1-25",
                DisplayName = "F1 25",
                ProcessNames = ["F1_25"],
                CloseAppsOnExit = true
            },
            new SimulatorProfile
            {
                Id = "acc",
                DisplayName = "Assetto Corsa Competizione",
                ProcessNames = ["AC2-Win64-Shipping", "acc"],
                CloseAppsOnExit = true
            }
        ]
    };
}
