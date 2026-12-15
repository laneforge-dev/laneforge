using Laneforge.Agents.Models.Identity;

namespace Laneforge.App.Costs.Insights.Rules;

internal readonly record struct ModelOutputKey(AgentId AgentId, string Model);
