using Laneforge.Agents.Common.Observed;

namespace Laneforge.Agents.Claude.Observed;

[SingletonService]
internal sealed class ClaudeObservedSessions(ClaudeLocations locations, ObservedLogFiles files, ObservedCatalog catalog) : IAgentObservedSessions
{
    public Task<IReadOnlyList<ObservedSource>> FindChangedAsync(ObservedScan scan, CancellationToken cancellationToken) =>
        Task.FromResult(files.FindChanged(ClaudeObservedFiles.Search(locations.Projects(scan.Settings)), scan.ModifiedAfter));

    public Task<ObservedSource?> FindAsync(string externalSessionId, AgentSettings settings, CancellationToken cancellationToken) =>
        Task.FromResult(ClaudeObservedFiles.Find(locations.Projects(settings), externalSessionId));

    public async Task<ObservedChunk> ReadAsync(ObservedSource source, ObservedCursor? cursor, AgentSettings settings, CancellationToken cancellationToken)
    {
        var typeInfo = ClaudeObservedJsonContext.Default.ObservedCursorDataClaudeObservedState;
        if (!ObservedCursorCodec.TryDecode(cursor, typeInfo, out var position, out var state))
        {
            state = new ClaudeObservedState();
            position = ObservedPosition.Start;
        }

        var events = new List<AgentEvent>();
        var read = await files.ReadAsync(source.Key, position, new ClaudeObservedLineParser(), state, events, cancellationToken);
        return new ObservedChunk(
            state.SessionId,
            state.Cwd,
            state.Title,
            state.Branch,
            state.TotalCost,
            events,
            state.TurnCompleted,
            read.Restarted || cursor is not null && position == ObservedPosition.Start,
            read.HasMore,
            ObservedCursorCodec.Encode(read.Next, state, typeInfo));
    }

    public Task<IReadOnlyList<ObservedSessionHead>> ListAsync(DateTimeOffset since, AgentSettings settings, CancellationToken cancellationToken) =>
        catalog.ListAsync<ClaudeObservedLineParser, ClaudeObservedState>(files.FindChanged(ClaudeObservedFiles.Search(locations.Projects(settings)), since), cancellationToken);

    public Task<ObservedSessionDetails> ReadDetailsAsync(ObservedSource source, AgentSettings settings, CancellationToken cancellationToken) =>
        catalog.ReadDetailsAsync<ClaudeObservedLineParser, ClaudeObservedState>(source, cancellationToken);
}
