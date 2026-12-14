namespace Laneforge.Agents.Models.Installation;

public sealed record AgentReadinessWarning(AgentReadinessWarningKind Kind, string Message);
