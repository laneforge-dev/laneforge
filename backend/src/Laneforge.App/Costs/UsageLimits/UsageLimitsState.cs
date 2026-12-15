using System.Collections.Concurrent;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.UsageLimits;
using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.App.Costs.UsageLimits;

[SingletonService]
internal sealed class UsageLimitsState(IRuntimeFactory runtime)
{
    private readonly ConcurrentDictionary<AgentId, UsageLimitEntry> _entries = new();
    private readonly Lock _gate = new();
    private Dictionary<AgentId, UsageLimitReading> _pushes = [];
    private List<UsageLimitRefreshRequest> _requests = [];

    public IKeyedLock<AgentId> Locks { get; } = runtime.CreateLock<AgentId>();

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

    public void Report(AgentId agentId, UsageLimitReading update)
    {
        lock (_gate)
        {
            _pushes[agentId] = _pushes.TryGetValue(agentId, out var pending) ? pending.MergeUpdate(update) : update;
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
