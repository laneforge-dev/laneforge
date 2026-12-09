using Laneforge.Host.Features.Share.Services;

namespace Laneforge.Host.Features.Share.Endpoints.ClaudeCodePreToolUse;

internal sealed class ClaudeCodePreToolUseCommandHandler(ClaudeToolUseSessions toolUses)
    : ICommandHandler<ClaudeCodePreToolUseCommand, bool>
{
    public ValueTask<bool> Handle(ClaudeCodePreToolUseCommand command, CancellationToken cancellationToken)
    {
        if (!string.Equals(command.ToolName, ShareFileTool.ClaudeToolName, StringComparison.Ordinal))
        {
            return ValueTask.FromResult(false);
        }

        if (command is { ToolUseId: { Length: > 0 } toolUseId, SessionId: { Length: > 0 } sessionId })
        {
            toolUses.Record(toolUseId, sessionId);
        }

        return ValueTask.FromResult(true);
    }
}
