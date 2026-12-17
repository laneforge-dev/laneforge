using Laneforge.Agents.Models.Events;

namespace Laneforge.App.Costs.Insights;

internal sealed record CostActivity(
    long Sequence,
    CostActivityKind Kind,
    DateTimeOffset CreatedAt,
    string? ToolUseId,
    string? ToolName,
    AgentToolCategory? ToolCategory,
    string? ToolInput,
    string? FilePath,
    int ResultLength,
    bool IsError);
