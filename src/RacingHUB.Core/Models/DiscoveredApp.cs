namespace RacingHUB.Core.Models;

/// <summary>
/// Represents a known sim-racing companion app detected on the user's machine
/// and offered as a 1-click suggestion to add to RacingHUB.
/// </summary>
public sealed record DiscoveredApp
{
    public required string Key { get; init; }

    public required string DisplayName { get; init; }

    public required string ExecutablePath { get; init; }

    public required string Category { get; init; }

    public required string Monogram { get; init; }

    public required string AccentColor { get; init; }
}
