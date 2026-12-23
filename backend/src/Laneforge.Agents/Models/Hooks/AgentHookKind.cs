namespace Laneforge.Agents.Models.Hooks;

[EnumText]
public enum AgentHookKind
{
    [Text("session-start")] SessionStart,
    [Text("session-end")] SessionEnd,
    [Text("stop")] Stop,
    [Text("wait")] Wait,
    [Text("permission-request")] PermissionRequest,
    [Text("activity")] Activity,
    [Text("pre-tool-use")] PreToolUse,
    [Text("share-file")] ShareFile
}
