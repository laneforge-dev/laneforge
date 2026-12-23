using System.Text.Json;
using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.UsageLimits;
using Laneforge.App.Abstraction.Events;
using Laneforge.App.Abstraction.Jobs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Costs.UsageLimits.Models;
using Laneforge.App.Costs.UsageLimits.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Errors;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Events;

namespace Laneforge.App.Costs.UsageLimits;

internal sealed partial class UsageLimitsRefresher(
    UsageLimitsState state,
    IRuntimeLocks locks,
    IAgentFactory agents,
    ISettings<AgentsSettings> agentSettings,
    IUnitOfWorkFactory units,
    IClientEventStream clientEvents,
    IOptions<UsageLimitsOptions> options,
    TimeProvider timeProvider,
    ILogger<UsageLimitsRefresher> logger) : IJobService
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var requests = state.TakeRefreshRequests();
        try
        {
            await using var work = units.Begin();
            foreach (var push in state.TakePushes())
            {
                using var lease = await locks.AcquireAsync(new UsageLimitsLock(push.AgentId), cancellationToken);
                await StoreAsync(work, state.Get(push.AgentId).Apply(push.Update, timeProvider.GetUtcNow(), options.Value), true, cancellationToken);
            }

            IReadOnlyList<IAgent> probed = requests.Count > 0 || clientEvents.SubscriberCount > 0 ? agents.All : [];
            foreach (var agent in probed)
            {
                if (!agent.Descriptor.HasUsageLimits)
                {
                    continue;
                }

                var id = agent.Descriptor.Id;
                var manual = IsRequested(requests, id);
                using var lease = await locks.AcquireAsync(new UsageLimitsLock(id), cancellationToken);
                var entry = state.Get(id);
                var now = timeProvider.GetUtcNow();
                var skip = manual ? entry.IsThrottled(now, options.Value) : !entry.IsDue(now);
                if ((!options.Value.Enabled && !manual) || skip)
                {
                    continue;
                }

                var reading = await ReadAsync(agent, cancellationToken);
                await StoreAsync(work, entry.Next(reading, timeProvider.GetUtcNow(), options.Value), reading.State == UsageLimitState.Available, cancellationToken);
            }

            await work.CommitAsync(cancellationToken);
        }
        finally
        {
            foreach (var request in requests)
            {
                state.Refreshes.TryResolve(request.Id, true);
            }
        }
    }

    private async Task<UsageLimitReading> ReadAsync(IAgent agent, CancellationToken cancellationToken)
    {
        try
        {
            return await agent.UsageLimits.ReadAsync(agentSettings.Current.For(agent.Descriptor.Id), cancellationToken);
        }
        catch (Exception exception) when (exception is ILaneforgeException)
        {
            LogReadFailed(agent.Descriptor.Id, exception.Message);
            return UsageLimitReading.Failed(UsageLimitState.Unavailable, Mapper.MapText(exception));
        }
    }

    private async Task StoreAsync(IUnitOfWork work, UsageLimitEntry entry, bool persist, CancellationToken cancellationToken)
    {
        state.Set(entry);
        if (persist && entry is { LastGood: { } good, FetchedAt: { } fetchedAt })
        {
            var payload = JsonSerializer.Serialize(good, UsageLimitsJsonContext.Default.UsageLimitReading);
            if (await work.Store.UsageLimitSnapshots.FindAsync(entry.AgentId, cancellationToken) is { } existing)
            {
                existing.Payload = payload;
                existing.FetchedAt = fetchedAt;
                work.Store.UsageLimitSnapshots.Update(existing);
            }
            else
            {
                work.Store.UsageLimitSnapshots.Add(new UsageLimitSnapshotRecord { AgentId = entry.AgentId, Payload = payload, FetchedAt = fetchedAt });
            }
        }

        work.Events.Publish(new UsageLimitsUpdatedEvent(Mapper.Map(entry, timeProvider.GetUtcNow(), options.Value.StaleAfter)));
    }

    private static bool IsRequested(IReadOnlyList<UsageLimitRefreshRequest> requests, AgentId agentId)
    {
        foreach (var request in requests)
        {
            if (request.AgentId is not { } requested || requested == agentId)
            {
                return true;
            }
        }

        return false;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Reading usage limits for {AgentId} failed: {Reason}")]
    private partial void LogReadFailed(AgentId agentId, string reason);
}
