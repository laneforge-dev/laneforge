using System.Collections.Concurrent;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.UsageLimits;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Abstraction.Testing;

namespace Laneforge.App.Costs.UsageLimits;

[SingletonService]
internal sealed class UsageLimitsState(IRuntimeFactory runtime, TimeProvider timeProvider) : IResettableState
{
    private readonly ConcurrentDictionary<AgentId, UsageLimitEntry> _entries = new();
    private readonly Lock _gate = new();
    private Dictionary<AgentId, UsageLimitReading> _pushes = [];
    private List<UsageLimitRefreshRequest> _requests = [];

    public IPendingWaiters<Guid, bool> Refreshes { get; } = runtime.CreateWaiters<Guid, bool>();

    public UsageLimitEntry Get(AgentId agentId) => _entries.TryGetValue(agentId, out var entry) ? entry : UsageLimitEntry.Empty(agentId);

    public void Load(IReadOnlyList<UsageLimitEntry> entries)
    {
        foreach (var entry in entries)
        {
            _entries[entry.AgentId] = entry;
        }
    }

    public void Set(UsageLimitEntry entry) => _entries[entry.AgentId] = entry;

    public ValueTask ResetAsync(CancellationToken cancellationToken)
    {
        _entries.Clear();
        lock (_gate)
        {
            _pushes = [];
            _requests = [];
        }

        Refreshes.CancelAll();
        return ValueTask.CompletedTask;
    }

    public void Report(AgentId agentId, UsageLimitReading update)
    {
        var now = timeProvider.GetUtcNow();
        var observed = update.ObservedBy(now, UsageLimitSource.Session);
        lock (_gate)
        {
            _pushes[agentId] = _pushes.TryGetValue(agentId, out var pending) ? pending.MergeUpdate(observed.ReconcileWith(pending, now)) : observed;
        }
    }

    public IReadOnlyList<UsageLimitPush> TakePushes()
    {
        Dictionary<AgentId, UsageLimitReading> pushes;
        lock (_gate)
        {
            if (_pushes.Count == 0)
            {
                return [];
            }

            pushes = _pushes;
            _pushes = [];
        }

        var result = new List<UsageLimitPush>(pushes.Count);
        foreach (var (agentId, update) in pushes)
        {
            result.Add(new UsageLimitPush(agentId, update));
        }

        return result;
    }

    public UsageLimitRefreshRequest RequestRefresh(AgentId? agentId) => RequestRefresh(UsageLimitRefreshRequest.Create(agentId));

    public UsageLimitRefreshRequest RequestRefresh(UsageLimitRefreshRequest request)
    {
        lock (_gate)
        {
            _requests.Add(request);
        }

        return request;
    }

    public IReadOnlyList<UsageLimitRefreshRequest> TakeRefreshRequests()
    {
        lock (_gate)
        {
            if (_requests.Count == 0)
            {
                return [];
            }

            var requests = _requests;
            _requests = [];
            return requests;
        }
    }
}
