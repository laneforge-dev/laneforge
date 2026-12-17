namespace Laneforge.Agents.Claude.Attachments;

[SingletonService]
internal sealed class ClaudeAttachments(IBufferPool pool) : IAgentAttachments
{
    public AgentAttachmentRules Rules => ClaudeAttachmentPlanner.Rules;

    public IReadOnlyList<PlannedAttachment> Plan(IReadOnlyList<AgentAttachment> attachments) =>
        ClaudeAttachmentPlanner.Plan(attachments, pool);
}
