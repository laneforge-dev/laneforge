namespace Laneforge.Contracts.Sessions.Models;

[EnumText]
public enum PendingInputSourceContract
{
    [Text("managed")] Managed,
    [Text("hook")] Hook
}
