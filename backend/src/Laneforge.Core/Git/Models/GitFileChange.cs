namespace Laneforge.Core.Git.Models;

internal sealed record GitFileChange(string Path, FileChangeKind ChangeKind);
