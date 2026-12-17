using Laneforge.Agents.Models.Events;

namespace Laneforge.App.Costs.Insights;

internal sealed record CostUsage(long EventSequence, DateTimeOffset OccurredAt, AgentUsage Usage, double? CostUsd, bool Estimated, bool Retry);
