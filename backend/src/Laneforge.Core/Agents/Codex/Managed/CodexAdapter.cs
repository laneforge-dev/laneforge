using System.Diagnostics;
using Laneforge.Core.Agents.Common;

namespace Laneforge.Core.Agents.Codex;

internal sealed class CodexAdapter(
    IAgentExecutableLocator executableLocator,
    IAgentProcessLauncher launcher,
    IOptions<CodexOptions> options,
    TimeProvider timeProvider) : IAgentVendor
{
    public AgentVendor Vendor => AgentVendor.Codex;

    public string DisplayName => "Codex";

    public string ExecutableName => "codex";

    public string StoredName => AgentVendorCatalog.CodexStoredName;

    public Task<IAgentRun> StartAsync(AgentStartRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var startInfo = launcher.CreateStartInfo(
            executableLocator.Resolve(ExecutableName, options.Value.ExecutablePath),
            request.WorkingDirectory,
            ["app-server"]);

        var process = launcher.Start(startInfo)
                      ?? throw new InvalidOperationException("The Codex process could not be started.");
        return Task.FromResult<IAgentRun>(new CodexRun(
            process,
            options.Value,
            timeProvider,
            AgentOptimizations.BuildInstructions(
                request.ConciseResponses,
                request.CompactCommandOutput,
                request.CompactCommandOutput && AgentOptimizations.IsRtkAvailable(executableLocator))));
    }
}
