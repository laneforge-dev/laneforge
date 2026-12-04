namespace Laneforge.Core.Radar.Models;

internal sealed record ChangedFile(
    string Path,
    FileChangeKind ChangeKind,
    bool Committed,
    bool Uncommitted,
    int Additions = 0,
    int Deletions = 0);
