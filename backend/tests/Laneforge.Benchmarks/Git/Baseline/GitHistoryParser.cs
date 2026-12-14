using System.Globalization;

namespace Laneforge.Benchmarks.Git.Baseline;

internal static class GitHistoryParser
{
    public const char FieldSeparator = '\u001f';

    public static IReadOnlyList<(string Sha, string Subject, string Author, DateTimeOffset At)> ParseCommitHeaders(string output) =>
    [
        .. output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split(FieldSeparator))
            .Where(fields => fields.Length == 4)
            .Select(fields => (fields[0], fields[1], fields[2], ParseDate(fields[3])))
    ];

    private static DateTimeOffset ParseDate(string value) =>
        DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : DateTimeOffset.MinValue;
}
