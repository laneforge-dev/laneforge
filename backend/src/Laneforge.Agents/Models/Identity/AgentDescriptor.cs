namespace Laneforge.Agents.Models.Identity;

public sealed record AgentDescriptor(
    AgentId Id,
    string DisplayName,
    string CommandName,
    string ExecutableName,
    AgentLiveMode LiveMode,
    bool CanForkActiveSession,
    bool HasUsageLimits);
