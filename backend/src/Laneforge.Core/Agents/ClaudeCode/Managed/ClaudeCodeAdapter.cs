using System.Diagnostics;
using Laneforge.Core.Agents.Common;

namespace Laneforge.Core.Agents.ClaudeCode;

internal sealed class ClaudeCodeAdapter(
    IAgentExecutableLocator executableLocator,
    IAgentProcessLauncher launcher,
    IOptions<ClaudeCodeOptions> options)
    : IAgentVendor
{
    public AgentVendor Vendor => AgentVendor.ClaudeCode;

    public string DisplayName => "Claude Code";

    public string ExecutableName => "claude";

    public string StoredName => AgentVendorCatalog.ClaudeCodeStoredName;

    public Task<IAgentRun> StartAsync(AgentStartRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var startInfo = launcher.CreateStartInfo(
            executableLocator.Resolve(ExecutableName, options.Value.ExecutablePath),
            request.WorkingDirectory,
            BuildArguments(request, request.CompactCommandOutput && AgentOptimizations.IsRtkAvailable(executableLocator)));

        foreach (var name in startInfo.Environment.Keys.Where(IsInheritedClaudeVariable).ToArray())
        {
            startInfo.Environment.Remove(name);
        }

        var process = launcher.Start(startInfo)
                      ?? throw new InvalidOperationException("The Claude Code process could not be started.");

        return Task.FromResult<IAgentRun>(new ClaudeCodeRun(process, options.Value.StopTimeout, request.ResumeSessionId));
    }

    internal static IReadOnlyList<string> BuildArguments(AgentStartRequest request, bool rtkAvailable)
    {
        var instructions = AgentOptimizations.BuildInstructions(
            request.ConciseResponses,
            request.CompactCommandOutput,
            rtkAvailable);
        return
        [
            "-p",
            "--input-format", "stream-json",
            "--output-format", "stream-json",
            "--verbose",
            "--permission-prompt-tool", "stdio",
            "--permission-mode", request.Mode,
            .. instructions is null ? [] : new[] { "--append-system-prompt", instructions },
            .. request.AttachmentDirectory is { Length: > 0 } attachmentDirectory ? ["--add-dir", attachmentDirectory] : Array.Empty<string>(),
            .. request.ResumeSessionId is { Length: > 0 } resumeSessionId ? ["--resume", resumeSessionId] : Array.Empty<string>()
        ];
    }

    internal static bool IsInheritedClaudeVariable(string name) =>
        name.StartsWith("CLAUDE", StringComparison.Ordinal)
        || name.Contains("CLAUDE_CODE", StringComparison.Ordinal);
}
