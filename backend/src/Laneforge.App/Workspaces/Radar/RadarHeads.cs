using Laneforge.Git.Models.Repositories;

namespace Laneforge.App.Workspaces.Radar;

internal sealed class RadarHeads
{
    private readonly Dictionary<string, string> _heads;

    public RadarHeads(IReadOnlyList<GitBranch> branches)
    {
        _heads = new Dictionary<string, string>(branches.Count, StringComparer.Ordinal);
        foreach (var branch in branches)
        {
            _heads[branch.Name] = branch.HeadCommit;
        }
    }

    public string? Find(string branch) => _heads.GetValueOrDefault(branch);
}
