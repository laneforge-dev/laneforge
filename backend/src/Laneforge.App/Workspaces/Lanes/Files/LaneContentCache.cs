using System.Diagnostics.CodeAnalysis;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;
using Laneforge.Git.Models.History;

namespace Laneforge.App.Workspaces.Lanes.Files;

[SingletonService]
internal sealed class LaneContentCache(IRuntimeFactory runtime)
{
    private const long ContentBudget = 64 * 1024 * 1024;

    private readonly IRuntimeCache<LaneContentKey, LaneFileContent> _files = runtime.CreateCache<LaneContentKey, LaneFileContent>(
        new RuntimeCacheOptions("lanes.content") { MaxBytes = ContentBudget },
        sizeOf: static content => content.SizeInBytes);

    private readonly IRuntimeCache<LaneHistoryKey, IReadOnlyList<GitCommit>> _history = runtime.CreateCache<LaneHistoryKey, IReadOnlyList<GitCommit>>(
        new RuntimeCacheOptions("lanes.history") { MaxEntries = 256 });

    public bool TryGet(LaneContentKey key, [MaybeNullWhen(false)] out LaneFileContent content) => _files.TryGet(key, out content);

    public void Set(LaneContentKey key, LaneFileContent content) => _files.Set(key, content);

    public bool TryGetHistory(LaneHistoryKey key, [MaybeNullWhen(false)] out IReadOnlyList<GitCommit> commits) => _history.TryGet(key, out commits);

    public void SetHistory(LaneHistoryKey key, IReadOnlyList<GitCommit> commits) => _history.Set(key, commits);
}
