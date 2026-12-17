namespace Laneforge.Contracts.Sessions.Models;

[EnumText]
public enum PendingInputKindContract
{
    [Text("approval")] Approval,
    [Text("question")] Question,
    [Text("plan")] Plan,
    [Text("elicitation")] Elicitation
}
