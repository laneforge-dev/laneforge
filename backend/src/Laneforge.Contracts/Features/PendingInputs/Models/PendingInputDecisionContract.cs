namespace Laneforge.Contracts.Features.PendingInputs.Models;

[EnumText]
public enum PendingInputDecisionContract
{
    [Text("allow")] Allow,
    [Text("allow-for-session")] AllowForSession,
    [Text("deny")] Deny
}
