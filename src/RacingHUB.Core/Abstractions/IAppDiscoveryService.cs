using RacingHUB.Core.Models;

namespace RacingHUB.Core.Abstractions;

/// <summary>
/// Scans common installation folders on the local machine for known sim-racing companion apps.
/// </summary>
public interface IAppDiscoveryService
{
    Task<IReadOnlyList<DiscoveredApp>> ScanInstalledAppsAsync(CancellationToken cancellationToken = default);
}
