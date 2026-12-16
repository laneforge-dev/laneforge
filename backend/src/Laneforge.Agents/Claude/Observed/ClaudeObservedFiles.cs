using Laneforge.Agents.Common.Observed;
using Laneforge.Agents.Common.Transcripts;

namespace Laneforge.Agents.Claude.Observed;

internal static class ClaudeObservedFiles
{
    public static ObservedSearch Search(string projects) => new(projects, "*.jsonl", 1, null);

    public static ObservedSource? Find(string projects, string externalSessionId)
    {
        if (!TranscriptPaths.IsSafeId(externalSessionId) || !Directory.Exists(projects))
        {
            return null;
        }

        var fileName = externalSessionId + ".jsonl";
        foreach (var folder in Directory.EnumerateDirectories(projects))
        {
            if (ObservedLogFiles.Describe(Path.Combine(folder, fileName)) is { } source)
            {
                return source;
            }
        }

        return null;
    }
}
