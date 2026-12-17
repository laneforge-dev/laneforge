namespace Laneforge.Contracts.AgentCatalog.Models;

public sealed record AgentCatalogEntryContract(
    string AgentId,
    string DisplayName,
    AgentLiveModeContract LiveMode,
    bool CanForkActiveSession,
    bool HasUsageLimits,
    AgentReadinessContract Readiness,
    AgentHookInstallContract Hooks);
