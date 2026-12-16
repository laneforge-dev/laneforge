namespace Laneforge.Contracts.Costs.Models;

public sealed record CostInsightContract(
    string Kind,
    CostInsightSeverityContract Severity,
    Guid? AgentId,
    string? AgentTitle,
    string Title,
    string Detail,
    IReadOnlyDictionary<string, string> Values,
    double? SavingsUsd,
    bool Measured,
    CostInsightSettingContract? Setting = null);
