using System.Globalization;
using Laneforge.Agents.Common.Observed;
using Laneforge.Agents.Common.Transcripts;

namespace Laneforge.Agents.Codex.Observed;

internal static class CodexObservedFiles
{
    public const string FilePattern = "rollout-*.jsonl";

    public static ObservedSearch Search(AgentSettings settings)
    {
        var root = CodexPaths.Sessions(settings);
        return new ObservedSearch(root, FilePattern, 3, (path, since) => ShouldRecurse(root, path, since));
    }

    public static bool ShouldRecurse(string root, string path, DateTimeOffset since)
    {
        if (path.Length <= root.Length + 1)
        {
            return true;
        }

        var relative = path.AsSpan(root.Length).TrimStart(Path.DirectorySeparatorChar).TrimStart(Path.AltDirectorySeparatorChar);
        var cutoff = since.UtcDateTime.Date.AddDays(-1);
        var year = 0;
        var month = 0;
        var day = 0;
        var segment = 0;
        foreach (var range in relative.SplitAny(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
        {
            if (!int.TryParse(relative[range], NumberStyles.None, CultureInfo.InvariantCulture, out var value))
            {
                return true;
            }

            switch (segment++)
            {
                case 0:
                    year = value;
                    break;
                case 1:
                    month = value;
                    break;
                case 2:
                    day = value;
                    break;
            }
        }

        return segment switch
        {
            1 => year >= cutoff.Year,
            2 => year > cutoff.Year || year == cutoff.Year && month >= cutoff.Month,
            3 => year > cutoff.Year || year == cutoff.Year && (month > cutoff.Month || month == cutoff.Month && day >= cutoff.Day),
            _ => true
        };
    }

    public static ObservedSource? Find(AgentSettings settings, string externalSessionId)
    {
        var root = CodexPaths.Sessions(settings);
        if (!TranscriptPaths.IsSafeId(externalSessionId) || !Directory.Exists(root))
        {
            return null;
        }

        var suffix = "-" + externalSessionId + ".jsonl";
        foreach (var year in Newest(root))
        {
            foreach (var month in Newest(year))
            {
                foreach (var day in Newest(month))
                {
                    foreach (var file in Directory.EnumerateFiles(day, FilePattern))
                    {
                        if (file.EndsWith(suffix, StringComparison.Ordinal) && ObservedLogFiles.Describe(file) is { } source)
                        {
                            return source;
                        }
                    }
                }
            }
        }

        return null;
    }

    private static List<string> Newest(string directory)
    {
        var folders = new List<string>(Directory.EnumerateDirectories(directory));
        folders.Sort(static (left, right) => string.CompareOrdinal(right, left));
        return folders;
    }
}
