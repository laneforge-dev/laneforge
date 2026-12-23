namespace Laneforge.Agents.Models.PendingInputs;

[EnumText]
public enum PendingInputDecision
{
    [Text("allow")] Allow,
    [Text("allow-for-session")] AllowForSession,
    [Text("deny")] Deny
}
