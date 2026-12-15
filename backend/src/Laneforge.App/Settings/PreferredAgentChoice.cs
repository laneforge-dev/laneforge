using Laneforge.Agents.Models.Identity;

namespace Laneforge.App.Settings;

internal readonly record struct PreferredAgentChoice(AgentId Agent, string? MissingAgentId);
