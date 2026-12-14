namespace Laneforge.Git.Overlaps;

internal static class LaneFileMerger
{
    public static IReadOnlyList<RadarChangedFile> Merge(
        IReadOnlyList<GitFileChange> committed,
        IReadOnlyList<GitFileChange> uncommitted,
        IReadOnlyDictionary<string, GitFileDiff> diffs)
    {
        var committedByPath = ByPath(committed);
        var uncommittedByPath = ByPath(uncommitted);
        var paths = new SortedSet<string>(committedByPath.Keys, StringComparer.Ordinal);
        paths.UnionWith(uncommittedByPath.Keys);
        var files = new RadarChangedFile[paths.Count];
        var index = 0;
        foreach (var path in paths)
        {
            var committedKind = committedByPath.TryGetValue(path, out var left) ? left : (GitChangeKind?)null;
            var uncommittedKind = uncommittedByPath.TryGetValue(path, out var right) ? right : (GitChangeKind?)null;
            diffs.TryGetValue(path, out var diff);
            files[index++] = new RadarChangedFile(
                path,
                EffectiveKind(committedKind, uncommittedKind),
                committedKind is not null,
                uncommittedKind is not null,
                diff?.Additions ?? 0,
                diff?.Deletions ?? 0);
        }

        return files;
    }

    public static GitChangeKind EffectiveKind(GitChangeKind? committed, GitChangeKind? uncommitted) =>
        (committed, uncommitted) switch
        {
            (_, GitChangeKind.Deleted) => GitChangeKind.Deleted,
            (GitChangeKind.Added, _) => GitChangeKind.Added,
            (GitChangeKind.Deleted, GitChangeKind.Added) => GitChangeKind.Modified,
            ({ } committedKind, null) => committedKind,
            (_, { } uncommittedKind) => uncommittedKind,
            _ => GitChangeKind.Modified
        };

    private static Dictionary<string, GitChangeKind> ByPath(IReadOnlyList<GitFileChange> changes)
    {
        var byPath = new Dictionary<string, GitChangeKind>(changes.Count, StringComparer.Ordinal);
        foreach (var change in changes)
        {
            byPath.TryAdd(change.Path, change.Kind);
        }

        return byPath;
    }
}
