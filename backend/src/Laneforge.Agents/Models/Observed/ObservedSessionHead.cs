namespace Laneforge.Agents.Models.Observed;

public sealed record ObservedSessionHead(ObservedSource Source, string ExternalSessionId, string? Cwd, string? Title, string? Branch, string? FirstPrompt, DateTimeOffset LastActivityAt);
