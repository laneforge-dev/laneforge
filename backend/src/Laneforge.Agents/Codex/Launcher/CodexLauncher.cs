namespace Laneforge.Agents.Codex.Launcher;

[SingletonService]
internal sealed class CodexLauncher : IAgentLauncher
{
    public const int NotNeededExitCode = 2;
    public const string Hint = "Codex shares sessions with the Laneforge app; run `codex` directly.";

    public async Task<int> LaunchAsync(AgentLaunchRequest request, IAgentLaunchHost host, CancellationToken cancellationToken)
    {
        await Console.Error.WriteLineAsync(Hint.AsMemory(), cancellationToken);
        return NotNeededExitCode;
    }
}
