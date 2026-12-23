namespace Laneforge.Agents.Models.Events;

public sealed record AgentToolCall(string ToolUseId, string Name, AgentToolCategory Category, string? Input, string? FilePath);
