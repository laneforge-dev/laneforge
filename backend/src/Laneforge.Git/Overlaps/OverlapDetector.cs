namespace Laneforge.Git.Overlaps;

internal static class OverlapDetector
{
    public static IReadOnlyList<RadarOverlap> Detect(IReadOnlyList<RadarLaneChanges> lanes)
    {
        var byPath = new Dictionary<string, List<OverlapEntry>>(StringComparer.Ordinal);
        foreach (var lane in lanes)
        {
            foreach (var file in lane.Files)
            {
                if (!byPath.TryGetValue(file.Path, out var entries))
                {
                    entries = [];
                    byPath[file.Path] = entries;
                }

                lane.Diffs.TryGetValue(file.Path, out var diff);
                entries.Add(new OverlapEntry(lane, file, diff));
            }
        }

        List<RadarOverlap> overlaps = [];
        foreach (var (path, entries) in byPath)
        {
            if (entries.Count < 2)
            {
                continue;
            }

            entries.Sort(static (left, right) => string.CompareOrdinal(left.Lane.DisplayName, right.Lane.DisplayName));
            var assessment = Assess(entries);
            var overlapLanes = new RadarOverlapLane[entries.Count];
            for (var index = 0; index < entries.Count; index++)
            {
                var entry = entries[index];
                overlapLanes[index] = new RadarOverlapLane(entry.Lane.Key, entry.File.Kind, entry.File.Committed, entry.File.Uncommitted);
            }

            overlaps.Add(new RadarOverlap(path, overlapLanes, assessment.Risk, assessment.Summary));
        }

        overlaps.Sort(static (left, right) =>
        {
            var risk = right.Risk.CompareTo(left.Risk);
            if (risk != 0)
            {
                return risk;
            }

            var count = right.Lanes.Count.CompareTo(left.Lanes.Count);
            return count != 0 ? count : string.CompareOrdinal(left.Path, right.Path);
        });
        return overlaps;
    }

    private static OverlapAssessment Assess(List<OverlapEntry> entries)
    {
        List<string> added = [];
        foreach (var entry in entries)
        {
            if (entry.File.Kind == GitChangeKind.Added)
            {
                added.Add(entry.Lane.DisplayName);
            }
        }

        if (added.Count > 1)
        {
            return new OverlapAssessment(RadarOverlapRisk.High, OverlapTexts.Added(added));
        }

        foreach (var entry in entries)
        {
            if (entry.File.Kind == GitChangeKind.Deleted)
            {
                return new OverlapAssessment(RadarOverlapRisk.High, OverlapTexts.Deleted(entry.Lane.DisplayName, OtherNames(entries, entry)));
            }
        }

        List<string> binary = [];
        foreach (var entry in entries)
        {
            if (entry.Diff is { IsBinary: true })
            {
                binary.Add(entry.Lane.DisplayName);
            }
        }

        if (binary.Count > 1)
        {
            return new OverlapAssessment(RadarOverlapRisk.High, OverlapTexts.Binary(binary));
        }

        return AssessHunks(entries);
    }

    private static OverlapAssessment AssessHunks(List<OverlapEntry> entries)
    {
        GitLineRange? conflict = null;
        var involved = new bool[entries.Count];
        for (var left = 0; left < entries.Count; left++)
        {
            for (var right = left + 1; right < entries.Count; right++)
            {
                if (entries[left].Diff is not { } leftDiff || entries[right].Diff is not { } rightDiff)
                {
                    continue;
                }

                foreach (var leftHunk in leftDiff.Hunks)
                {
                    foreach (var rightHunk in rightDiff.Hunks)
                    {
                        if (!leftHunk.Intersects(rightHunk))
                        {
                            continue;
                        }

                        involved[left] = true;
                        involved[right] = true;
                        var range = new GitLineRange(
                            Math.Max(leftHunk.Start, rightHunk.Start),
                            Math.Min(leftHunk.End, rightHunk.End),
                            leftHunk.IsInsertion && rightHunk.IsInsertion);
                        conflict = conflict is { } current
                            ? new GitLineRange(Math.Min(current.Start, range.Start), Math.Max(current.End, range.End), current.IsInsertion && range.IsInsertion)
                            : range;
                    }
                }
            }
        }

        if (conflict is { } found)
        {
            List<string> editors = [];
            for (var index = 0; index < entries.Count; index++)
            {
                if (involved[index])
                {
                    editors.Add(entries[index].Lane.DisplayName);
                }
            }

            return new OverlapAssessment(RadarOverlapRisk.High, OverlapTexts.SameLines(editors, found));
        }

        List<string> all = new(entries.Count);
        List<GitLineRange> spans = [];
        foreach (var entry in entries)
        {
            all.Add(entry.Lane.DisplayName);
            if (entry.Diff is { Hunks.Count: > 0 } diff)
            {
                var start = int.MaxValue;
                var end = int.MinValue;
                foreach (var hunk in diff.Hunks)
                {
                    start = Math.Min(start, hunk.Start);
                    end = Math.Max(end, hunk.End);
                }

                spans.Add(new GitLineRange(start, end, false));
            }
        }

        spans.Sort(static (left, right) => left.Start.CompareTo(right.Start));
        return new OverlapAssessment(RadarOverlapRisk.Low, OverlapTexts.SeparateEdits(all, spans));
    }

    private static List<string> OtherNames(List<OverlapEntry> entries, OverlapEntry excluded)
    {
        List<string> names = [];
        foreach (var entry in entries)
        {
            if (!ReferenceEquals(entry.Lane, excluded.Lane))
            {
                names.Add(entry.Lane.DisplayName);
            }
        }

        return names;
    }
}
