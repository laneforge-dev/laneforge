using Laneforge.Core.Agents.Exceptions;

namespace Laneforge.Core.Agents.Transcripts;

internal static class TranscriptPaths
{
    public static IEnumerable<string> Existing(IEnumerable<string> paths) =>
        paths.Where(path => File.Exists(path) || Directory.Exists(path)).Distinct(StringComparer.Ordinal);

    public static IEnumerable<string> FilesIn(string folder, string pattern, SearchOption option = SearchOption.TopDirectoryOnly) =>
        Directory.Exists(folder) ? Directory.EnumerateFiles(folder, pattern, option) : [];

    public static IEnumerable<string> FoldersIn(string folder, string pattern, SearchOption option = SearchOption.TopDirectoryOnly) =>
        Directory.Exists(folder) ? Directory.EnumerateDirectories(folder, pattern, option) : [];

    public static void Delete(IEnumerable<string> paths)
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
                throw new AgentTranscriptDeleteException($"'{path}' could not be deleted: {exception.Message}", exception);
            }
        }
    }

    public static bool IsSafeId(string? externalSessionId) =>
        !string.IsNullOrWhiteSpace(externalSessionId)
        && externalSessionId.IndexOfAny([.. Path.GetInvalidFileNameChars(), '*', '?', '/', '\\']) < 0
        && externalSessionId is not ("." or "..");
}
