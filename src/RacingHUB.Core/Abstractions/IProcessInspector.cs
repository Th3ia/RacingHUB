namespace RacingHUB.Core.Abstractions;

/// <summary>
/// Inspects currently running OS processes without leaking handles or allocating unnecessarily.
/// </summary>
public interface IProcessInspector
{
    /// <summary>
    /// Clears <paramref name="buffer"/> and populates it with the names of all currently running processes.
    /// Reusing the same <see cref="HashSet{T}"/> across polling ticks avoids repeated allocations.
    /// </summary>
    void PopulateRunningProcessNames(HashSet<string> buffer);
}
