namespace Laneforge.Contracts.Features.PendingInputs.Models;

[EnumText]
public enum PendingInputSourceContract
{
    [Text("managed")] Managed,
    [Text("hook")] Hook
}
