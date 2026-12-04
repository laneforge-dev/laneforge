using System.Globalization;
using System.Text;

namespace Laneforge.Core.Git;

internal static class GitDiffParser
{
    private const string DiffHeader = "diff --git ";
    private const string HunkHeader = "@@ -";

    public static IReadOnlyList<GitFileDiff> Parse(string patch)
    {
        List<GitFileDiff> files = [];
        string? path = null;
        var additions = 0;
        var deletions = 0;
        var binary = false;
        List<GitLineRange> hunks = [];

        void Flush()
        {
            if (path is not null)
            {
                files.Add(new GitFileDiff(path, additions, deletions, [.. hunks], binary));
            }
        }

        foreach (var line in patch.Split('\n'))
        {
            if (line.StartsWith(DiffHeader, StringComparison.Ordinal))
            {
                Flush();
                path = HeaderPath(line[DiffHeader.Length..]);
                additions = 0;
                deletions = 0;
                binary = false;
                hunks = [];
                continue;
            }

            if (path is null)
            {
                continue;
            }

            if (line.StartsWith(HunkHeader, StringComparison.Ordinal))
            {
                if (OldRange(line) is { } range)
                {
                    hunks.Add(range);
                }
            }
            else if (line.StartsWith("Binary files ", StringComparison.Ordinal))
            {
                binary = true;
            }
            else if (line.StartsWith("+++ ", StringComparison.Ordinal) || line.StartsWith("--- ", StringComparison.Ordinal))
            {
                continue;
            }
            else if (line.StartsWith('+'))
            {
                additions++;
            }
            else if (line.StartsWith('-'))
            {
                deletions++;
            }
        }

        Flush();
        return files;
    }

    public static GitLineRange WholeFile(int lineCount) => new(1, Math.Max(lineCount, 1));

    private static GitLineRange? OldRange(string line)
    {
        var end = line.IndexOf(' ', HunkHeader.Length);
        if (end < 0)
        {
            return null;
        }

        var spec = line[HunkHeader.Length..end];
        var comma = spec.IndexOf(',', StringComparison.Ordinal);
        var startText = comma < 0 ? spec : spec[..comma];
        var countText = comma < 0 ? "1" : spec[(comma + 1)..];
        if (!int.TryParse(startText, NumberStyles.None, CultureInfo.InvariantCulture, out var start)
            || !int.TryParse(countText, NumberStyles.None, CultureInfo.InvariantCulture, out var count))
        {
            return null;
        }

        return count == 0
            ? new GitLineRange(Math.Max(start, 1), Math.Max(start, 1), IsInsertion: true)
            : new GitLineRange(start, start + count - 1);
    }

    private static string HeaderPath(string header)
    {
        if (header.StartsWith('"'))
        {
            return Unquote(header[..(header.IndexOf("\" \"", StringComparison.Ordinal) + 1)])[2..];
        }

        var pathLength = (header.Length - "a/ b/".Length) / 2;
        return header.Substring("a/".Length, pathLength);
    }

    private static string Unquote(string quoted)
    {
        var builder = new StringBuilder();
        List<byte> bytes = [];
        for (var index = 1; index < quoted.Length - 1; index++)
        {
            var current = quoted[index];
            if (current != '\\')
            {
                FlushBytes();
                builder.Append(current);
                continue;
            }

            var next = quoted[++index];
            if (next is >= '0' and <= '7' && index + 2 < quoted.Length)
            {
                bytes.Add((byte)Convert.ToInt32(quoted.Substring(index, 3), 8));
                index += 2;
                continue;
            }

            FlushBytes();
            builder.Append(next switch
            {
                'n' => '\n',
                't' => '\t',
                _ => next
            });
        }

        FlushBytes();
        return builder.ToString();

        void FlushBytes()
        {
            if (bytes.Count > 0)
            {
                builder.Append(Encoding.UTF8.GetString([.. bytes]));
                bytes.Clear();
            }
        }
    }
}
