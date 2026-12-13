namespace Laneforge.Host.Features.Share.Endpoints.ClaudePreToolUse;

internal sealed record ClaudeCodePreToolUseCommand(string? SessionId, string? ToolName, string? ToolUseId) : ICommand<bool>;
