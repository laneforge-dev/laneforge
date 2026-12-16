using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;

namespace Laneforge.Agents.Codex.Daemon;

internal readonly record struct CodexDaemonKey(string Home) : ICacheKey<CodexDaemonStatus>
{
    public static RuntimeCacheOptions Options { get; } = new("codex.daemon-status") { Lifetime = TimeSpan.FromSeconds(60) };
}
