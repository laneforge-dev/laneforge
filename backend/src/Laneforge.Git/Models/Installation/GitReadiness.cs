namespace Laneforge.Git.Models.Installation;

[EnumText]
public enum GitReadiness
{
    [Text("ready")] Ready,
    [Text("not-found")] NotFound,
    [Text("too-old")] TooOld
}
