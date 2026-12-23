namespace Laneforge.Agents.Common.Transcripts;

internal static class TranscriptPaths
{
    public static IReadOnlyList<string> Existing(IEnumerable<string> paths)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var existing = new List<string>();
        foreach (var path in paths)
        {
            if ((File.Exists(path) || Directory.Exists(path)) && seen.Add(path))
            {
                existing.Add(path);
            }
        }

        existing.Sort(StringComparer.Ordinal);
        return existing;
    }

    public static IEnumerable<string> FilesIn(string folder, string pattern, SearchOption option = SearchOption.TopDirectoryOnly) =>
        Directory.Exists(folder) ? Directory.EnumerateFiles(folder, pattern, option) : [];

    public static IEnumerable<string> FoldersIn(string folder, string pattern, SearchOption option = SearchOption.TopDirectoryOnly) =>
        Directory.Exists(folder) ? Directory.EnumerateDirectories(folder, pattern, option) : [];

    public static void Delete(AgentId agent, string? externalSessionId, IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, recursive: true);
                }
                else if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                throw new AgentTranscriptDeleteException(agent, externalSessionId, TranscriptDeleteProblem.FileLocked, $"'{path}' could not be deleted: {exception.Message}", new ErrorValues { { "path", path }, { ErrorValues.Detail, exception.Message } });
            }
        }
    }

    public static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    public static bool IsSafeId(string? externalSessionId) =>
        !string.IsNullOrWhiteSpace(externalSessionId)
        && externalSessionId.IndexOfAny([.. Path.GetInvalidFileNameChars(), '*', '?', '/', '\\']) < 0
        && externalSessionId is not ("." or "..");
}
