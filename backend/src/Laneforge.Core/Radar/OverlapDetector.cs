using System.Globalization;
using Laneforge.Core.Git;

namespace Laneforge.Core.Radar;

internal static class OverlapDetector
{
    public static IReadOnlyList<Overlap> Detect(IReadOnlyList<Lane> lanes) =>
    [
        .. lanes
            .SelectMany(lane => lane.ChangedFiles.Select(file => (Lane: lane, File: file)))
            .GroupBy(entry => entry.File.Path, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group =>
            {
                List<(Lane Lane, ChangedFile File)> entries = [.. group.OrderBy(entry => entry.Lane.Name, StringComparer.Ordinal)];
                var assessment = Assess(entries);
                return new Overlap(
                    group.Key,
                    [
                        .. entries.Select(entry => new OverlapLane(
                            entry.Lane.Id,
                            entry.Lane.Name,
                            entry.File.ChangeKind,
                            entry.File.Committed,
                            entry.File.Uncommitted))
                    ])
                {
                    Risk = assessment.Risk,
                    Summary = assessment.Summary
                };
            })
            .OrderByDescending(overlap => overlap.Risk)
            .ThenByDescending(overlap => overlap.Lanes.Count)
            .ThenBy(overlap => overlap.Path, StringComparer.Ordinal)
    ];

    private static Assessment Assess(IReadOnlyList<(Lane Lane, ChangedFile File)> entries)
    {
        var lanes = entries.Count == 2 ? "both lanes" : string.Create(CultureInfo.InvariantCulture, $"{entries.Count} lanes");
        var added = entries.Count(entry => entry.File.ChangeKind == FileChangeKind.Added);
        if (added > 1)
        {
            return new Assessment(OverlapRisk.High, Capitalize(added == entries.Count ? $"Added in {lanes}" : string.Create(CultureInfo.InvariantCulture, $"Added in {added} lanes")));
        }

        if (entries.FirstOrDefault(entry => entry.File.ChangeKind == FileChangeKind.Deleted) is { Lane: not null } deleted)
        {
            return new Assessment(OverlapRisk.High, $"Deleted in {deleted.Lane.Name}, changed in {OtherNames(entries, deleted.Lane)}");
        }

        var diffs = entries.Select(entry => entry.Lane.Diffs.GetValueOrDefault(entry.File.Path)).ToArray();
        if (diffs.Count(diff => diff is { IsBinary: true }) > 1)
        {
            return new Assessment(OverlapRisk.High, Capitalize($"Binary file changed in {lanes}"));
        }

        GitLineRange? conflict = null;
        SortedSet<int> involved = [];
        for (var left = 0; left < diffs.Length; left++)
        {
            for (var right = left + 1; right < diffs.Length; right++)
            {
                foreach (var range in Intersections(diffs[left], diffs[right]))
                {
                    involved.Add(left);
                    involved.Add(right);
                    conflict = conflict is null
                        ? range
                        : new GitLineRange(
                            Math.Min(conflict.Start, range.Start),
                            Math.Max(conflict.End, range.End),
                            conflict.IsInsertion && range.IsInsertion);
                }
            }
        }

        if (conflict is not null)
        {
            var editors = involved.Count == entries.Count
                ? Capitalize(lanes)
                : string.Join(" and ", involved.Select(index => entries[index].Lane.Name));
            return new Assessment(OverlapRisk.High, $"{editors} {(conflict.IsInsertion ? "insert" : "edit")} {Lines(conflict)}");
        }

        List<GitLineRange> spans =
        [
            .. diffs
                .Where(diff => diff is { Hunks.Count: > 0 })
                .Select(diff => new GitLineRange(diff!.Hunks.Min(hunk => hunk.Start), diff.Hunks.Max(hunk => hunk.End)))
                .OrderBy(span => span.Start)
        ];
        return new Assessment(OverlapRisk.Low, spans.Count == 0
            ? "Separate edits"
            : $"Separate edits: {string.Join(", ", spans.Select(Lines))}");
    }

    private static IEnumerable<GitLineRange> Intersections(GitFileDiff? left, GitFileDiff? right)
    {
        if (left is null || right is null)
        {
            yield break;
        }

        foreach (var leftHunk in left.Hunks)
        {
            foreach (var rightHunk in right.Hunks.Where(leftHunk.Intersects))
            {
                yield return new GitLineRange(
                    Math.Max(leftHunk.Start, rightHunk.Start),
                    Math.Min(leftHunk.End, rightHunk.End),
                    leftHunk.IsInsertion && rightHunk.IsInsertion);
            }
        }
    }

    private static string OtherNames(IReadOnlyList<(Lane Lane, ChangedFile File)> entries, Lane excluded) =>
        string.Join(", ", entries.Where(entry => !ReferenceEquals(entry.Lane, excluded)).Select(entry => entry.Lane.Name));

    private static string Lines(GitLineRange range) =>
        range.IsInsertion
            ? string.Create(CultureInfo.InvariantCulture, $"after line {range.Start}")
            : range.Start == range.End
            ? string.Create(CultureInfo.InvariantCulture, $"line {range.Start}")
            : string.Create(CultureInfo.InvariantCulture, $"lines {range.Start}–{range.End}");

    private static string Capitalize(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    private sealed record Assessment(OverlapRisk Risk, string Summary);
}
