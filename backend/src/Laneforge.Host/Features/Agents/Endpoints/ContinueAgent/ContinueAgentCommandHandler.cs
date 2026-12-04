using Laneforge.Host.Features.Agents.Exceptions;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.LiveSessions.Services;
using Laneforge.Host.Features.Settings.Services;

namespace Laneforge.Host.Features.Agents.Endpoints.ContinueAgent;

internal sealed class ContinueAgentCommandHandler(
    ObservedSessionIngestor ingestor,
    AgentSessionManager manager,
    SettingsService settingsService,
    LiveSessionRegistry liveSessions,
    ILaneforgeDatabase database,
    ClaudeTerminalHandoff handoff,
    IClaudeTerminalProcesses processes)
    : ICommandHandler<ContinueAgentCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(ContinueAgentCommand command, CancellationToken cancellationToken)
    {
        var current = await database.AgentSessions.GetRequiredAsync(command.AgentId, cancellationToken);
        if (await handoff.RequestAsync(current, cancellationToken))
        {
            return current.ToContract(false, liveSessions);
        }

        if (current is { Kind: AgentSessionKind.Observed, Vendor: AgentVendor.ClaudeCode, ExternalSessionId: { } id }
            && await processes.IsActiveAsync(id, cancellationToken) is true)
        {
            throw new AgentSessionActiveException(command.AgentId);
        }

        var mode = (await settingsService.GetAsync(cancellationToken)).DefaultMode;
        var canForkActiveThread = current.Vendor == AgentVendor.Codex;
        var session = await ingestor.TakeOverAsync(
            command.AgentId,
            command.TerminalClosed || canForkActiveThread,
            mode,
            cancellationToken);
        return session.ToContract(manager.IsLive(session.Id), liveSessions);
    }
}
