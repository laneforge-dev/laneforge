using System.Collections.Concurrent;
using Laneforge.Host.Features.LiveSessions.Models;

namespace Laneforge.Host.Features.LiveSessions.Services;

[SingletonService]
internal sealed class ClaudeTerminalLeases
{
    public ConcurrentDictionary<string, ClaudeTerminalLease> Launches { get; } = new(StringComparer.OrdinalIgnoreCase);
}
