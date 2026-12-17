namespace Laneforge.Contracts.Workspaces.Models;

public sealed record RepositoryBranchContract(string Name, string HeadCommit, bool IsBase, bool IsLane);
