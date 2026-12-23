namespace Laneforge.Agents.Codex.Attachments;

[SingletonService]
internal sealed class CodexAttachments : IAgentAttachments
{
    public AgentAttachmentRules Rules => CodexAttachmentPlanner.Rules;

    public IReadOnlyList<PlannedAttachment> Plan(IReadOnlyList<AgentAttachment> attachments) => CodexAttachmentPlanner.Plan(attachments);
}
