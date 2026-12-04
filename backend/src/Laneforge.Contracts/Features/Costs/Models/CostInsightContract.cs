namespace Laneforge.Contracts.Features.Costs.Models;

public sealed record CostInsightContract(
    string Kind,
    CostInsightSeverityContract Severity,
    Guid? AgentId,
    string? AgentTitle,
    string Title,
    string Detail,
    double? SavingsUsd,
    bool Measured,
    CostInsightSettingContract? Setting = null);
