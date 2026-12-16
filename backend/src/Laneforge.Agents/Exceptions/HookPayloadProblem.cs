namespace Laneforge.Agents.Exceptions;

[EnumText]
public enum HookPayloadProblem
{
    [Text("not-an-object")] NotAnObject,
    [Text("path-missing")] PathMissing
}
