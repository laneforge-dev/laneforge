using Laneforge.Core.Agents.Observed.Options;
using Laneforge.Core.Agents.Transcripts.Models;

namespace Laneforge.Core.Agents.Transcripts;

internal sealed class ClaudeCodeTranscriptStore(IOptions<ObservedSessionsOptions> options) : IAgentTranscriptStore
{
    public AgentVendor Vendor => AgentVendor.ClaudeCode;

    public AgentTranscriptFiles Find(string? externalSessionId, IReadOnlyList<string> knownTranscripts)
    {
        if (!TranscriptPaths.IsSafeId(externalSessionId))
        {
            return new AgentTranscriptFiles([.. TranscriptPaths.Existing(knownTranscripts)], []);
        }

        var id = externalSessionId!;
        var projects = options.Value.ClaudeProjectsPath;
        var home = options.Value.ClaudeHomePath;
        var projectFolders = TranscriptPaths.FoldersIn(projects, "*").ToList();
        var logs = knownTranscripts.Concat(projectFolders.SelectMany(folder => TranscriptPaths.FilesIn(folder, $"{id}.jsonl")));
        var subagents = projectFolders.SelectMany(folder => TranscriptPaths.FoldersIn(folder, id));
        IEnumerable<string> leftovers =
        [
            Path.Combine(home, "file-history", id),
            Path.Combine(home, "session-env", id),
            Path.Combine(home, "tasks", id),
            Path.Combine(home, "debug", $"{id}.txt"),
            .. TranscriptPaths.FilesIn(Path.Combine(home, "todos"), $"{id}-*.json")
        ];
        return new AgentTranscriptFiles(
            [.. TranscriptPaths.Existing(logs.Concat(subagents)).Order(StringComparer.Ordinal)],
            [.. TranscriptPaths.Existing(leftovers).Order(StringComparer.Ordinal)]);
    }

    public Task DeleteAsync(string? externalSessionId, AgentTranscriptFiles files, bool includeLeftovers, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        TranscriptPaths.Delete(files.Transcripts);
        if (includeLeftovers)
        {
            TranscriptPaths.Delete(files.Leftovers);
        }

        return Task.CompletedTask;
    }
}
