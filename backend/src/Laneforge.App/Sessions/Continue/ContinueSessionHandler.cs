using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.AgentCatalog;
using Laneforge.App.Abstraction.Costs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Live;
using Laneforge.App.Live.Channels;
using Laneforge.App.Live.Handoff;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.Observed;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.App.Settings;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.Continue;

internal sealed class ContinueSessionHandler(
    ILaneforgeStore store,
    IAgentFactory agents,
    IBudgetGuard budget,
    IAgentAvailability availability,
    ISettings<AgentsSettings> agentSettings,
    IRuntimeLocks locks,
    TerminalLeases leases,
    ObservedIngestion ingestion,
    SessionViews views,
    IOptions<LiveOptions> options,
    TimeProvider time) : ICommandHandler<ContinueSessionCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(ContinueSessionCommand command, CancellationToken cancellationToken)
    {
        var session = await store.AgentSessions.GetRequiredAsync(command.SessionId, cancellationToken);
        if (session.Kind != AgentSessionKindContract.Observed)
        {
            throw new SessionAlreadyManagedException(session.Id);
        }

        budget.EnsureNewWorkAllowed(session.TotalCostUsd);
        await availability.EnsureReadyAsync(session.AgentId, cancellationToken);
        using var lifecycle = await locks.AcquireAsync(new SessionLifecycleLock(session.Id), cancellationToken);
        var externalId = session.ExternalSessionId ?? throw new SessionNotResumableException(session.Id);
        var agent = agents.Get(session.AgentId);
        if (agent.Descriptor.LiveMode == AgentLiveMode.Exclusive)
        {
            var key = new LiveChannelKey(session.AgentId, externalId);
            var now = time.GetUtcNow();
            using (await locks.AcquireAsync(new TerminalHandoffLock(key), cancellationToken))
            {
                if (leases.IsReturnedRecently(key, now))
                {
                    throw new SessionActiveException(session.Id);
                }

                if (leases.RequestTakeover(key, now))
                {
                    return await views.ToContractAsync(session, cancellationToken);
                }
            }

            if (await agent.LiveSessions.IsHeldAsync(externalId, agentSettings.Current.For(session.AgentId), cancellationToken))
            {
                throw new SessionActiveException(session.Id);
            }

            if (!command.TerminalClosed && now - session.UpdatedAt < options.Value.ActiveWindow)
            {
                throw new SessionActiveException(session.Id);
            }
        }

        await ingestion.CatchUpAsync(session, cancellationToken);
        return await views.ToContractAsync(await ingestion.TakeOverAsync(session.Id, cancellationToken), cancellationToken);
    }
}
