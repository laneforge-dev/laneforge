using System.Collections.Concurrent;
using Laneforge.Core.Agents.Verification;
using Laneforge.Host.Features.Agents.Models;

namespace Laneforge.Host.Features.Agents.Services;

[SingletonService]
internal sealed class VerificationTracker
{
    private const int MaximumPending = 4096;

    private readonly ConcurrentDictionary<string, string> _pending = new(StringComparer.Ordinal);

    public VerificationOutcome? Observe(Guid sessionId, AgentEvent agentEvent)
    {
        if (agentEvent.ToolUseId is not { } toolUseId)
        {
            return null;
        }

        var key = $"{sessionId:N}:{toolUseId}";
        if (agentEvent.Kind == AgentEventKind.ToolUse)
        {
            if (VerificationCommands.CommandOf(agentEvent) is { } command && VerificationCommands.IsVerification(command))
            {
                if (_pending.Count >= MaximumPending)
                {
                    _pending.Clear();
                }

                _pending[key] = VerificationCommands.Display(command);
            }

            return null;
        }

        return agentEvent.Kind == AgentEventKind.ToolResult && _pending.TryRemove(key, out var pending)
            ? new VerificationOutcome(pending, !agentEvent.IsError)
            : null;
    }
}
