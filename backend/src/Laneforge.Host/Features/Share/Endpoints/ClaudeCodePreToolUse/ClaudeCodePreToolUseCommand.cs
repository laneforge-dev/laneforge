namespace Laneforge.Host.Features.Share.Endpoints.ClaudeCodePreToolUse;

internal sealed record ClaudeCodePreToolUseCommand(string? SessionId, string? ToolName, string? ToolUseId) : ICommand<bool>;
