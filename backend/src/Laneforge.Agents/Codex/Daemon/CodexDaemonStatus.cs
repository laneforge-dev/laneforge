using Laneforge.Agents.Common.Installation;

namespace Laneforge.Agents.Codex.Daemon;

internal sealed record CodexDaemonStatus(bool Running, AgentVersion? CliVersion, AgentVersion? AppServerVersion, bool SignedIn, string? SocketPath)
{
    public static readonly CodexDaemonStatus NotRunning = new(false, null, null, false, null);

    public bool Outdated => AppServerVersion is { } server && CliVersion is { } cli && server < cli;

    public bool Usable => Running && !Outdated && SignedIn && SocketPath is not null;
}
