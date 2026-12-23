namespace Laneforge.Contracts.Workspaces.Models;

public sealed record LaneGitFileContract(string Path, FileChangeKindContract ChangeKind);
