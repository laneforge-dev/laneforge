using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Transcripts;

namespace Laneforge.Testing.Agents;

public sealed class FakeAgentTranscripts(AgentId agent) : IAgentTranscripts
{
    private readonly Dictionary<string, AgentTranscriptFiles> _files = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _failures = new(StringComparer.Ordinal);
    private readonly List<AgentTranscriptFiles> _deleted = [];
    private readonly List<AgentTranscriptFiles> _deletedWithLeftovers = [];
    private Func<Task>? _onFind;

    public IReadOnlyList<AgentTranscriptFiles> Deleted => _deleted;

    public IReadOnlyList<AgentTranscriptFiles> DeletedWithLeftovers => _deletedWithLeftovers;

    public FakeAgentTranscripts WithFiles(string externalSessionId, AgentTranscriptFiles files)
    {
        lock (_files)
        {
            _files[externalSessionId] = files;
        }

        return this;
    }

    public FakeAgentTranscripts FailDelete(string externalSessionId, string reason)
    {
        lock (_files)
        {
            _failures[externalSessionId] = reason;
        }

        return this;
    }

    public FakeAgentTranscripts OnFind(Func<Task> action)
    {
        lock (_files)
        {
            _onFind = action;
        }

        return this;
    }

    public FakeAgentTranscripts AllowDelete(string externalSessionId)
    {
        lock (_files)
        {
            _failures.Remove(externalSessionId);
        }

        return this;
    }

    public async Task<AgentTranscriptFiles> FindAsync(string? externalSessionId, IReadOnlyList<string> knownTranscripts, AgentSettings settings, CancellationToken cancellationToken)
    {
        Func<Task>? action;
        lock (_files)
        {
            action = _onFind;
        }

        if (action is not null)
        {
            await action();
        }

        lock (_files)
        {
            return externalSessionId is not null && _files.TryGetValue(externalSessionId, out var files)
                ? files
                : new AgentTranscriptFiles(knownTranscripts, []);
        }
    }

    public Task DeleteAsync(string? externalSessionId, AgentTranscriptFiles files, bool includeLeftovers, AgentSettings settings, CancellationToken cancellationToken)
    {
        lock (_files)
        {
            if (externalSessionId is not null && _failures.TryGetValue(externalSessionId, out var reason))
            {
                throw new AgentTranscriptDeleteException(agent, externalSessionId, TranscriptDeleteProblem.SessionOpen, reason);
            }

            _deleted.Add(files);
            if (includeLeftovers)
            {
                _deletedWithLeftovers.Add(files);
            }
        }

        return Task.CompletedTask;
    }
}
