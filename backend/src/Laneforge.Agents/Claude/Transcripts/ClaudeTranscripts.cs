using Laneforge.Agents.Common.Transcripts;

namespace Laneforge.Agents.Claude.Transcripts;

[SingletonService]
internal sealed class ClaudeTranscripts(ClaudeLocations locations) : IAgentTranscripts
{
    public Task<AgentTranscriptFiles> FindAsync(string? externalSessionId, IReadOnlyList<string> knownTranscripts, AgentSettings settings, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TranscriptPaths.IsSafeId(externalSessionId))
        {
            return Task.FromResult(new AgentTranscriptFiles(TranscriptPaths.Existing(knownTranscripts), []));
        }

        var id = externalSessionId!;
        var home = locations.Home(settings);
        var transcripts = new List<string>(knownTranscripts);
        foreach (var folder in TranscriptPaths.FoldersIn(locations.Projects(settings), "*"))
        {
            transcripts.AddRange(TranscriptPaths.FilesIn(folder, $"{id}.jsonl"));
            transcripts.AddRange(TranscriptPaths.FoldersIn(folder, id));
        }

        var leftovers = new List<string>
        {
            Path.Combine(home, "file-history", id),
            Path.Combine(home, "session-env", id),
            Path.Combine(home, "tasks", id),
            Path.Combine(home, "debug", $"{id}.txt")
        };
        leftovers.AddRange(TranscriptPaths.FilesIn(Path.Combine(home, "todos"), $"{id}-*.json"));
        return Task.FromResult(new AgentTranscriptFiles(TranscriptPaths.Existing(transcripts), TranscriptPaths.Existing(leftovers)));
    }

    public Task DeleteAsync(string? externalSessionId, AgentTranscriptFiles files, bool includeLeftovers, AgentSettings settings, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        TranscriptPaths.Delete(ClaudeAgent.Id, externalSessionId, files.Transcripts);
        if (includeLeftovers)
        {
            TranscriptPaths.Delete(ClaudeAgent.Id, externalSessionId, files.Leftovers);
        }

        return Task.CompletedTask;
    }
}
