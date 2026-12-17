namespace Laneforge.Agents.Abstraction.Parts;

public interface IAgentObservedSessions
{
    Task<IReadOnlyList<ObservedSource>> FindChangedAsync(ObservedScan scan, CancellationToken cancellationToken);
    Task<ObservedSource?> FindAsync(string externalSessionId, AgentSettings settings, CancellationToken cancellationToken);
    Task<ObservedChunk> ReadAsync(ObservedSource source, ObservedCursor? cursor, AgentSettings settings, CancellationToken cancellationToken);
    Task<IReadOnlyList<ObservedSessionHead>> ListAsync(DateTimeOffset since, AgentSettings settings, CancellationToken cancellationToken);
    Task<ObservedSessionDetails> ReadDetailsAsync(ObservedSource source, AgentSettings settings, CancellationToken cancellationToken);
}
