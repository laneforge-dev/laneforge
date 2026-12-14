namespace Laneforge.Agents.Abstraction.Parts;

public interface IAgentUsageLimits
{
    Task<UsageLimitReading> ReadAsync(AgentSettings settings, CancellationToken cancellationToken);
    IAsyncEnumerable<UsageLimitReading> Updates(AgentSettings settings, CancellationToken cancellationToken);
}
