namespace Laneforge.Agents.Models.Events;

public sealed record ToolFinished(string ToolUseId, string? Text, bool IsError, string? ResultData, IReadOnlyList<AgentMediaCapture> Media) : AgentEvent;
