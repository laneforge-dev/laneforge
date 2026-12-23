using Laneforge.Agents.Abstraction;

namespace Laneforge.App.Sessions.Start;

internal sealed record StartAgentChoice(IAgent Agent, string? Model, string? Effort);
