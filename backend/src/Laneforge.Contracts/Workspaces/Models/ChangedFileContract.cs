namespace Laneforge.Contracts.Workspaces.Models;

public sealed record ChangedFileContract(
    string Path,
    FileChangeKindContract ChangeKind,
    bool Committed,
    bool Uncommitted,
    int Additions,
    int Deletions);
