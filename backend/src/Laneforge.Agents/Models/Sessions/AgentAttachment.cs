namespace Laneforge.Agents.Models.Sessions;

public sealed record AgentAttachment(Guid Id, string Name, string Path, string MediaType, long Size);
