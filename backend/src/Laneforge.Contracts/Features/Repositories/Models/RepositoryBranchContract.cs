namespace Laneforge.Contracts.Features.Repositories.Models;

public sealed record RepositoryBranchContract(string Name, string HeadCommit, bool IsBase, bool IsLane);
