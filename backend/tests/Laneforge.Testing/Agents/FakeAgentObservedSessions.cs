using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Observed;

namespace Laneforge.Testing.Agents;

public sealed class FakeAgentObservedSessions : IAgentObservedSessions
{
    private readonly List<ObservedSource> _sources = [];
    private readonly Dictionary<string, Queue<ObservedChunk>> _chunks = new(StringComparer.Ordinal);
    private readonly List<ObservedSessionHead> _heads = [];

    public FakeAgentObservedSessions AddChunk(ObservedSource source, ObservedChunk chunk)
    {
        lock (_chunks)
        {
            if (!_chunks.TryGetValue(source.Key, out var queue))
            {
                queue = new Queue<ObservedChunk>();
                _chunks[source.Key] = queue;
                _sources.Add(source);
            }

            queue.Enqueue(chunk);
        }

        return this;
    }

    public FakeAgentObservedSessions AddHead(ObservedSessionHead head)
    {
        lock (_chunks)
        {
            _heads.Add(head);
        }

        return this;
    }

    public Task<IReadOnlyList<ObservedSource>> FindChangedAsync(ObservedScan scan, CancellationToken cancellationToken)
    {
        lock (_chunks)
        {
            return Task.FromResult<IReadOnlyList<ObservedSource>>([.. _sources.Where(source => source.ChangedAt > scan.ModifiedAfter)]);
        }
    }

    public Task<ObservedSource?> FindAsync(string externalSessionId, AgentSettings settings, CancellationToken cancellationToken)
    {
        lock (_chunks)
        {
            var head = _heads.FirstOrDefault(candidate => candidate.ExternalSessionId == externalSessionId);
            if (head is not null)
            {
                return Task.FromResult<ObservedSource?>(head.Source);
            }

            var source = _sources.FirstOrDefault(candidate =>
                _chunks[candidate.Key].Any(chunk => chunk.ExternalSessionId == externalSessionId));
            return Task.FromResult(source);
        }
    }

    public Task<ObservedChunk> ReadAsync(ObservedSource source, ObservedCursor? cursor, AgentSettings settings, CancellationToken cancellationToken)
    {
        lock (_chunks)
        {
            if (_chunks.TryGetValue(source.Key, out var queue) && queue.TryDequeue(out var chunk))
            {
                return Task.FromResult(chunk);
            }

            return Task.FromResult(new ObservedChunk(null, null, null, null, null, [], false, false, false, cursor ?? new ObservedCursor(string.Empty)));
        }
    }

    public Task<IReadOnlyList<ObservedSessionHead>> ListAsync(DateTimeOffset since, AgentSettings settings, CancellationToken cancellationToken)
    {
        lock (_chunks)
        {
            return Task.FromResult<IReadOnlyList<ObservedSessionHead>>([.. _heads.Where(head => head.LastActivityAt >= since)]);
        }
    }

    public Task<ObservedSessionDetails> ReadDetailsAsync(ObservedSource source, AgentSettings settings, CancellationToken cancellationToken)
    {
        lock (_chunks)
        {
            var head = _heads.First(candidate => candidate.Source.Key == source.Key);
            return Task.FromResult(new ObservedSessionDetails(head, null, null, 0));
        }
    }
}
