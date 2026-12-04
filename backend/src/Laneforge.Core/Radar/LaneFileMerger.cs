namespace Laneforge.Core.Radar;

internal static class LaneFileMerger
{
    public static IReadOnlyList<ChangedFile> Merge(
        IReadOnlyList<GitFileChange> committed,
        IReadOnlyList<GitFileChange> uncommitted)
    {
        var committedByPath = committed.DistinctBy(change => change.Path).ToDictionary(change => change.Path, StringComparer.Ordinal);
        var uncommittedByPath = uncommitted.DistinctBy(change => change.Path).ToDictionary(change => change.Path, StringComparer.Ordinal);

        return
        [
            .. committedByPath.Keys
                .Union(uncommittedByPath.Keys, StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .Select(path =>
                {
                    var committedChange = committedByPath.GetValueOrDefault(path);
                    var uncommittedChange = uncommittedByPath.GetValueOrDefault(path);
                    return new ChangedFile(
                        path,
                        EffectiveChangeKind(committedChange, uncommittedChange),
                        committedChange is not null,
                        uncommittedChange is not null);
                })
        ];
    }

    private static FileChangeKind EffectiveChangeKind(GitFileChange? committed, GitFileChange? uncommitted) =>
        (committed?.ChangeKind, uncommitted?.ChangeKind) switch
        {
            (_, FileChangeKind.Deleted) => FileChangeKind.Deleted,
            (FileChangeKind.Added, _) => FileChangeKind.Added,
            (FileChangeKind.Deleted, FileChangeKind.Added) => FileChangeKind.Modified,
            ({ } committedKind, null) => committedKind,
            (_, { } uncommittedKind) => uncommittedKind,
            _ => FileChangeKind.Modified
        };
}
