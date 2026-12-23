namespace Laneforge.Contracts.Tasks.Requests;

public sealed record UpdateAgentTaskRequest(long Revision, string? Title = null, string? Description = null);
