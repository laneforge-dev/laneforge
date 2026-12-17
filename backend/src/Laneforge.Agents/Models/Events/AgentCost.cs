namespace Laneforge.Agents.Models.Events;

public sealed record AgentCost(double? TurnUsd, double? TotalUsd, AgentCostSource Source);
