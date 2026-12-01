using RacingHUB.Core.Models;

namespace RacingHUB.Core.Abstractions;

/// <summary>
/// Persists and loads <see cref="HubConfiguration"/>.
/// </summary>
public interface IConfigurationStore
{
    Task<HubConfiguration> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(HubConfiguration configuration, CancellationToken cancellationToken = default);
}
