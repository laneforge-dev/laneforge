namespace Laneforge.Contracts.Workspaces.Models;

public sealed record RepositoryTaskPrefixContract(string Prefix, bool IsDefault, int TaskCount, int? FirstNumber, int? LastNumber);
