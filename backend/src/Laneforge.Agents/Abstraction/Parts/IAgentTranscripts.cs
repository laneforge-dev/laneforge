namespace Laneforge.Agents.Abstraction.Parts;

public interface IAgentTranscripts
{
    Task<AgentTranscriptFiles> FindAsync(string? externalSessionId, IReadOnlyList<string> knownTranscripts, AgentSettings settings, CancellationToken cancellationToken);
    Task DeleteAsync(string? externalSessionId, AgentTranscriptFiles files, bool includeLeftovers, AgentSettings settings, CancellationToken cancellationToken);
}
