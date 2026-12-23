namespace Laneforge.Contracts.Tasks.Models;

public sealed record TaskProvenanceContract(Guid SessionId, string Agent, string? LaneName);
