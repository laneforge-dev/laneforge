namespace Laneforge.Host.Abstraction.LiveSessions;

internal interface IClaudeTerminalProcesses
{
    Task<bool?> IsActiveAsync(string externalSessionId, CancellationToken cancellationToken);
}
