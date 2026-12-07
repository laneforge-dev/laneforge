using System.Collections.Concurrent;
using Laneforge.Host.Features.UsageLimits.Models;

namespace Laneforge.Host.Features.UsageLimits.Services;

[SingletonService]
internal sealed class UsageLimitsCache
{
    public static readonly IReadOnlyList<AgentVendor> Providers = [AgentVendor.ClaudeCode, AgentVendor.Codex];

    private readonly ConcurrentDictionary<AgentVendor, SemaphoreSlim> _locks = new();

    public ConcurrentDictionary<AgentVendor, UsageLimitEntry> Entries { get; } = new();

    public SemaphoreSlim LoadLock { get; } = new(1, 1);

    public bool Loaded { get; set; }

    public SemaphoreSlim LockFor(AgentVendor provider) => _locks.GetOrAdd(provider, _ => new SemaphoreSlim(1, 1));

    public UsageLimitEntry Get(AgentVendor provider) => Entries.GetValueOrDefault(provider) ?? UsageLimitEntry.Empty(provider);
}
