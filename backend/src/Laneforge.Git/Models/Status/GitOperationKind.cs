namespace Laneforge.Git.Models.Status;

[EnumText]
public enum GitOperationKind
{
    [Text("none")] None,
    [Text("merge")] Merge,
    [Text("rebase")] Rebase
}
