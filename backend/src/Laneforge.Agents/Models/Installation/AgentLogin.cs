namespace Laneforge.Agents.Models.Installation;

public sealed record AgentLogin(AgentLoginMethod Method, string? Account, DateTimeOffset? ExpiresAt);
