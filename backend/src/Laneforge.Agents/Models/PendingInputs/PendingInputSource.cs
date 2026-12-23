namespace Laneforge.Agents.Models.PendingInputs;

[EnumText]
public enum PendingInputSource
{
    [Text("managed")] Managed,
    [Text("hook")] Hook
}
