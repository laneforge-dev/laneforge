using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Insights;

internal sealed record CostInsight(string Kind, CostInsightSeverityContract Severity, Guid? SessionId, string Title, string Detail, IReadOnlyDictionary<string, string> Values, double? SavingsUsd, bool Measured);
