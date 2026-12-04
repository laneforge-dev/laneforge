using System.Globalization;
using System.Text.RegularExpressions;

namespace Laneforge.Core.Git;

internal static partial class GitHistoryParser
{
    public const char FieldSeparator = '\u001f';

    public static IReadOnlyList<(string Sha, string Subject, string Author, DateTimeOffset At)> ParseCommitHeaders(string output) =>
    [
        .. output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split(FieldSeparator))
            .Where(fields => fields.Length == 4)
            .Select(fields => (fields[0], fields[1], fields[2], ParseDate(fields[3])))
    ];

    public static IReadOnlyList<(string Reference, string Sha, string? Branch, string Message, DateTimeOffset At)> ParseStashHeaders(string output) =>
    [
        .. output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split(FieldSeparator))
            .Where(fields => fields.Length == 4)
            .Select(fields =>
            {
                var match = StashSubject().Match(fields[2]);
                return match.Success
                    ? (fields[0], fields[1], (string?)match.Groups["branch"].Value, match.Groups["message"].Value, ParseDate(fields[3]))
                    : (fields[0], fields[1], (string?)null, fields[2], ParseDate(fields[3]));
            })
    ];

    private static DateTimeOffset ParseDate(string value) =>
        DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : DateTimeOffset.MinValue;

    [GeneratedRegex("^(?:WIP on|On) (?<branch>[^:]+): (?<message>.*)$")]
    private static partial Regex StashSubject();
}
