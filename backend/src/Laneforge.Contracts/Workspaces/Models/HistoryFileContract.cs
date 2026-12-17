namespace Laneforge.Contracts.Workspaces.Models;

public sealed record HistoryFileContract(string Path, FileChangeKindContract ChangeKind);
