using Laneforge.Cli.Commands.Radar.Models;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Abstraction.Overlaps;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Overlaps;
using Laneforge.Git.Models.Repositories;

namespace Laneforge.Cli.Commands.Radar;

[SingletonService]
internal sealed class RadarAnalysis(IGit git, IConflictRadar radar, TimeProvider time)
{
    public async Task<RadarOutput> RunAsync(GitRepositoryLocation location, CancellationToken cancellationToken)
    {
        try
        {
            var repository = git.In(location.MainWorktreePath);
            var branches = await repository.Branch.ListAsync(cancellationToken);
            var baseCommit = branches.FirstOrDefault(branch => string.Equals(branch.Name, location.BaseBranch, StringComparison.Ordinal))?.HeadCommit
                             ?? await repository.RevParseAsync(location.BaseBranch, cancellationToken);
            if (baseCommit is null)
            {
                return Failed(location, $"The base branch '{location.BaseBranch}' does not exist anymore.");
            }

            var candidates = RadarCandidates.From(location, baseCommit, branches, await repository.Worktree.ListAsync(cancellationToken));
            return await AnalyzeAsync(location, baseCommit, candidates, cancellationToken);
        }
        catch (Exception exception) when (exception is GitCommandException or IOException)
        {
            return Failed(location, exception.Message);
        }
    }

    private async Task<RadarOutput> AnalyzeAsync(GitRepositoryLocation location, string baseCommit, IReadOnlyList<RadarCandidate> candidates, CancellationToken cancellationToken)
    {
        var lanes = new List<RadarLaneOutput>(candidates.Count);
        var changes = new List<RadarLaneChanges>(candidates.Count);
        foreach (var candidate in candidates)
        {
            if (await ReadAsync(candidate, cancellationToken) is not { } lane)
            {
                lanes.Add(new RadarLaneOutput(candidate.Query.DisplayName, candidate.Kind, 0, 0, 0, false));
                continue;
            }

            if (candidate.IsBaseBranch && !lane.HasUncommittedChanges)
            {
                continue;
            }

            changes.Add(lane);
            lanes.Add(new RadarLaneOutput(
                lane.DisplayName, candidate.Kind, lane.Divergence.Ahead, lane.Divergence.Behind, lane.Files.Count, lane.HasUncommittedChanges));
        }

        var names = changes.ToDictionary(lane => lane.Key, lane => lane.DisplayName, StringComparer.Ordinal);
        return new RadarOutput(
            location.BaseBranch,
            baseCommit,
            time.GetUtcNow(),
            lanes,
            [.. radar.FindOverlaps(changes).Select(overlap => new RadarOverlapOutput(overlap.Path, [.. overlap.Lanes.Select(lane => names[lane.Key])]))],
            null);
    }

    private async Task<RadarLaneChanges?> ReadAsync(RadarCandidate candidate, CancellationToken cancellationToken)
    {
        try
        {
            return await radar.ReadLaneAsync(candidate.Query, cancellationToken);
        }
        catch (GitCommandException)
        {
            return null;
        }
    }

    private RadarOutput Failed(GitRepositoryLocation location, string error) =>
        new(location.BaseBranch, string.Empty, time.GetUtcNow(), [], [], error);
}
