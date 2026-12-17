namespace Laneforge.App.Sessions.Share;

[EnumText]
public enum ShareFileProblem
{
    [Text("missing")] Missing,
    [Text("unreadable")] Unreadable,
    [Text("folder-unknown")] FolderUnknown
}
