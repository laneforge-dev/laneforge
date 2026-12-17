namespace Laneforge.Agents.Models.PendingInputs;

[EnumText]
public enum PendingInputKind
{
    [Text("approval")] Approval,
    [Text("question")] Question,
    [Text("plan")] Plan,
    [Text("elicitation")] Elicitation
}
