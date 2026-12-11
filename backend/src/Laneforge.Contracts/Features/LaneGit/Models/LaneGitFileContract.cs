using Laneforge.Contracts.Features.Radar.Models;

namespace Laneforge.Contracts.Features.LaneGit.Models;

public sealed record LaneGitFileContract(string Path, FileChangeKindContract ChangeKind);
