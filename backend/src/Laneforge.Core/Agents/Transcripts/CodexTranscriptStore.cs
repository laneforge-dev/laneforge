using Laneforge.Core.Agents.Codex;
using Laneforge.Core.Agents.Exceptions;
using Laneforge.Core.Agents.Observed.Options;
using Laneforge.Core.Agents.Transcripts.Models;

namespace Laneforge.Core.Agents.Transcripts;

internal sealed class CodexTranscriptStore(
    IOptions<ObservedSessionsOptions> options,
    IOptions<CodexOptions> codexOptions,
    IAgentExecutableLocator executableLocator,
    CodexAppServerProbe probe) : IAgentTranscriptStore
{
    private const string ExecutableName = "codex";
    private const string ActiveWriterMessage = "active writer";

    public AgentVendor Vendor => AgentVendor.Codex;

    public AgentTranscriptFiles Find(string? externalSessionId, IReadOnlyList<string> knownTranscripts)
    {
        if (!TranscriptPaths.IsSafeId(externalSessionId))
        {
            return new AgentTranscriptFiles([.. TranscriptPaths.Existing(knownTranscripts)], []);
        }

        var id = externalSessionId!;
        var home = options.Value.CodexHomePath;
        var rollouts = knownTranscripts
            .Concat(TranscriptPaths.FilesIn(options.Value.CodexSessionsPath, $"rollout-*-{id}.jsonl", SearchOption.AllDirectories))
            .Concat(TranscriptPaths.FilesIn(Path.Combine(home, "archived_sessions"), $"rollout-*-{id}.jsonl", SearchOption.AllDirectories));
        var leftovers = TranscriptPaths.FilesIn(Path.Combine(home, "shell_snapshots"), $"{id}*");
        return new AgentTranscriptFiles(
            [.. TranscriptPaths.Existing(rollouts).Order(StringComparer.Ordinal)],
            [.. TranscriptPaths.Existing(leftovers).Order(StringComparer.Ordinal)]);
    }

    public async Task DeleteAsync(string? externalSessionId, AgentTranscriptFiles files, bool includeLeftovers, CancellationToken cancellationToken)
    {
        if (TranscriptPaths.IsSafeId(externalSessionId) && files.Transcripts.Count > 0)
        {
            await DeleteThreadAsync(externalSessionId!, cancellationToken);
        }

        TranscriptPaths.Delete(files.Transcripts);
        if (includeLeftovers)
        {
            TranscriptPaths.Delete(files.Leftovers);
        }
    }

    private async Task DeleteThreadAsync(string threadId, CancellationToken cancellationToken)
    {
        if (executableLocator.TryResolve(ExecutableName, codexOptions.Value.ExecutablePath) is not { } executable)
        {
            return;
        }

        var response = await probe.RequestAsync(
            executable,
            id => CodexMessages.ThreadDelete(id, threadId),
            new Dictionary<string, string>(StringComparer.Ordinal) { ["CODEX_HOME"] = options.Value.CodexHomePath },
            cancellationToken);
        if (response?.Error?.Message is { } message && message.Contains(ActiveWriterMessage, StringComparison.OrdinalIgnoreCase))
        {
            throw new AgentTranscriptDeleteException($"Codex still has the thread {threadId} open. Close it in Codex and try again.");
        }
    }
}
