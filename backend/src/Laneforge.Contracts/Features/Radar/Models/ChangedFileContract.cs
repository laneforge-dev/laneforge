namespace Laneforge.Contracts.Features.Radar.Models;

public sealed record ChangedFileContract(
    string Path,
    FileChangeKindContract ChangeKind,
    bool Committed,
    bool Uncommitted,
    int Additions,
    int Deletions);
