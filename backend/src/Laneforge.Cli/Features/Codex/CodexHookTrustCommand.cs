using Laneforge.Core.Abstraction.Agents;

namespace Laneforge.Cli.Features.Codex;

[RegisterCommands]
internal sealed class CodexHookTrustCommand(IAgentProcessLauncher launcher)
{
    /// <summary>Trust the installed Laneforge Codex plugin hooks</summary>
    /// <param name="codexPath">Path to the Codex command</param>
    /// <param name="folder">Folder used for Codex hook discovery</param>
    /// <param name="cancellationToken">Cancels the request</param>
    [Command("codex trust-hooks")]
    public async Task TrustAsync(
        [Argument] string codexPath,
        [Argument] string folder,
        CancellationToken cancellationToken = default) =>
        await new CodexHookTrustClient(launcher).TrustAsync(codexPath, folder, cancellationToken);

    /// <summary>Remove trust state for the installed Laneforge Codex plugin hooks</summary>
    /// <param name="codexPath">Path to the Codex command</param>
    /// <param name="folder">Folder used for Codex hook discovery</param>
    /// <param name="cancellationToken">Cancels the request</param>
    [Command("codex untrust-hooks")]
    public async Task UntrustAsync(
        [Argument] string codexPath,
        [Argument] string folder,
        CancellationToken cancellationToken = default) =>
        await new CodexHookTrustClient(launcher).UntrustAsync(codexPath, folder, cancellationToken);
}
