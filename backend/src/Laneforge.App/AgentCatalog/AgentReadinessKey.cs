using Laneforge.Agents.Models.Identity;

namespace Laneforge.App.AgentCatalog;

internal readonly record struct AgentReadinessKey(AgentId Agent, AgentSettings Settings);
