using System.Globalization;
using Laneforge.Git.Texts;

namespace Laneforge.Git.Overlaps;

internal static class OverlapTexts
{
    private const string Lanes = "lanes";
    private const string Lane = "lane";
    private const string Start = "start";
    private const string End = "end";
    private const string Ranges = "ranges";
    private const string NoRanges = "none";

    public static DisplayText Added(List<string> lanes) =>
        new(GitTextCodes.OverlapAdded, $"Added in {Names(lanes)}", new ErrorValues { { Lanes, List(lanes) } });

    public static DisplayText Deleted(string lane, List<string> others) =>
        new(GitTextCodes.OverlapDeleted, $"Deleted in {lane}, changed in {Names(others)}", new ErrorValues { { Lane, lane }, { Lanes, List(others) } });

    public static DisplayText Binary(List<string> lanes) =>
        new(GitTextCodes.OverlapBinary, $"Binary file changed in {Names(lanes)}", new ErrorValues { { Lanes, List(lanes) } });

    public static DisplayText SameLines(List<string> lanes, GitLineRange range) => range.IsInsertion
        ? new DisplayText(GitTextCodes.OverlapSameInsertion, $"{Names(lanes)} insert {Lines(range)}", new ErrorValues { { Lanes, List(lanes) }, { Start, range.Start } })
        : new DisplayText(GitTextCodes.OverlapSameLines, $"{Names(lanes)} edit {Lines(range)}", new ErrorValues { { Lanes, List(lanes) }, { Start, range.Start }, { End, range.End } });

    public static DisplayText SeparateEdits(List<string> lanes, List<GitLineRange> ranges)
    {
        if (ranges.Count == 0)
        {
            return new DisplayText(GitTextCodes.OverlapSeparateEdits, $"Separate edits in {Names(lanes)}", new ErrorValues { { Lanes, List(lanes) }, { Ranges, NoRanges } });
        }

        var values = new ErrorValues { { Lanes, List(lanes) }, { Ranges, string.Join(", ", ranges.Select(Numbers)) } };
        return new DisplayText(GitTextCodes.OverlapSeparateEdits, $"Separate edits in {Names(lanes)}: {string.Join(", ", ranges.Select(Lines))}", values);
    }

    private static string List(List<string> names) => string.Join(", ", names);

    private static string Names(List<string> names) => names.Count switch
    {
        0 => string.Empty,
        1 => names[0],
        _ => string.Join(", ", names.GetRange(0, names.Count - 1)) + " and " + names[^1]
    };

    private static string Numbers(GitLineRange range) =>
        range.Start == range.End
            ? range.Start.ToString(CultureInfo.InvariantCulture)
            : string.Create(CultureInfo.InvariantCulture, $"{range.Start}–{range.End}");

    private static string Lines(GitLineRange range) =>
        range.IsInsertion
            ? $"after line {range.Start.ToString(CultureInfo.InvariantCulture)}"
            : range.Start == range.End
                ? $"line {Numbers(range)}"
                : $"lines {Numbers(range)}";
}
