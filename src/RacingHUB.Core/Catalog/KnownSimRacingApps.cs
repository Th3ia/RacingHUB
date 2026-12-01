namespace RacingHUB.Core.Catalog;

/// <summary>
/// Signature describing a well-known sim-racing companion tool so RacingHUB can detect it automatically.
/// </summary>
public sealed record KnownAppSignature
{
    public required string Key { get; init; }

    public required string DisplayName { get; init; }

    public required string Category { get; init; }

    public required string Monogram { get; init; }

    public required string AccentColor { get; init; }

    /// <summary>
    /// Executable filenames (case-insensitive) that identify this tool.
    /// </summary>
    public required IReadOnlyList<string> ExecutableNames { get; init; }

    /// <summary>
    /// Relative paths under standard Windows roots (ProgramFiles, ProgramFilesX86, LocalAppData)
    /// checked first for instant O(1) detection.
    /// </summary>
    public IReadOnlyList<string> KnownRelativePaths { get; init; } = [];
}

/// <summary>
/// Built-in catalog of popular sim-racing companion apps for auto-discovery.
/// </summary>
public static class KnownSimRacingApps
{
    public static IReadOnlyList<KnownAppSignature> All { get; } =
    [
        new KnownAppSignature
        {
            Key = "fanatec",
            DisplayName = "Fanatec Control Panel",
            Category = "Volante / Base",
            Monogram = "FN",
            AccentColor = "#C93B3B",
            ExecutableNames = ["FanatecControlPanel.exe", "FanaLab.exe"],
            KnownRelativePaths =
            [
                @"Fanatec\Fanatec Wheel\FanatecControlPanel.exe",
                @"Fanatec\FanaLab\Control\FanaLab.exe"
            ]
        },
        new KnownAppSignature
        {
            Key = "simhub",
            DisplayName = "SimHub",
            Category = "Hápticos / Dash",
            Monogram = "SH",
            AccentColor = "#2E86DE",
            ExecutableNames = ["SimHubWPF.exe"],
            KnownRelativePaths =
            [
                @"SimHub\SimHubWPF.exe"
            ]
        },
        new KnownAppSignature
        {
            Key = "trading-paints",
            DisplayName = "Trading Paints",
            Category = "Liveries",
            Monogram = "TP",
            AccentColor = "#E67E22",
            ExecutableNames = ["Trading Paints.exe", "TradingPaints.exe"],
            KnownRelativePaths =
            [
                @"Trading Paints\Trading Paints.exe",
                @"Programs\Trading Paints\Trading Paints.exe"
            ]
        },
        new KnownAppSignature
        {
            Key = "simconnect-manager",
            DisplayName = "SimConnect Manager",
            Category = "Conectividad",
            Monogram = "SC",
            AccentColor = "#16A085",
            ExecutableNames = ["SimConnectManager.exe", "SimConnect Manager.exe"],
            KnownRelativePaths =
            [
                @"SimConnect Manager\SimConnectManager.exe",
                @"SimConnect Manager\SimConnect Manager.exe",
                @"Programs\SimConnect Manager\SimConnectManager.exe"
            ]
        },
        new KnownAppSignature
        {
            Key = "edge-overlays",
            DisplayName = "Edge Overlays",
            Category = "Overlay",
            Monogram = "EO",
            AccentColor = "#8E44AD",
            ExecutableNames = ["EdgeOverlays.exe", "Edge Overlays.exe", "EdgeOverlay.exe"],
            KnownRelativePaths =
            [
                @"Edge Overlays\Edge Overlays.exe",
                @"Edge Overlays\EdgeOverlays.exe",
                @"Programs\Edge Overlays\Edge Overlays.exe",
                @"Programs\Edge Overlays\EdgeOverlays.exe"
            ]
        }
    ];
}
