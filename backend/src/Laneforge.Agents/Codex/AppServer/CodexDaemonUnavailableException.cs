namespace Laneforge.Agents.Codex.AppServer;

internal sealed class CodexDaemonUnavailableException(string socketPath, Exception? inner)
    : Exception($"The Codex daemon socket {socketPath} is not usable.", inner);
