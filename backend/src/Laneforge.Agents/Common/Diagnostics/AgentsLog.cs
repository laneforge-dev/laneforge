using Microsoft.Extensions.Logging;

namespace Laneforge.Agents.Common.Diagnostics;

internal static partial class AgentsLog
{
    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "The Codex daemon for {Home} is not usable ({Reason}); sessions use the stdio app-server.")]
    public static partial void DaemonFallback(ILogger logger, string home, string reason);

    [LoggerMessage(EventId = 2, Level = LogLevel.Debug, Message = "A {Agent} output line could not be parsed.")]
    public static partial void ParseFailed(ILogger logger, string agent);

    [LoggerMessage(EventId = 3, Level = LogLevel.Warning, Message = "Claude Code reported model usage for a usage read; Claude usage reads are disabled")]
    public static partial void ClaudeUsageDisabled(ILogger logger);
}
